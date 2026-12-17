using Microsoft.EntityFrameworkCore;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure.IsEmirleri;

/// <summary>
/// Liste sorgusu: sayım için bir, sayfa (toplamlarla birlikte) için bir sorgu; satır başına ek sorgu yoktur (R5).
/// Toplam/bakiye formülü burada değil <c>Ucretlendirme</c>'dedir; burada yalnızca ham toplamlar alınır.
/// </summary>
public sealed class EfIsEmriSorguDeposu(IDbContextFactory<ServisTakipDbContext> fabrika) : IIsEmriSorguDeposu
{
    public async Task<IsEmriHamSayfa> ListeleAsync(IsEmriListeSorgusu sorgu, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(sorgu);
        await using var baglam = await fabrika.CreateDbContextAsync(ct).ConfigureAwait(false);

        var filtreli = Filtrele(baglam, sorgu);
        var toplamKayit = await filtreli.CountAsync(ct).ConfigureAwait(false);

        var satirlar = await (
            from i in filtreli.OrderByDescending(x => x.AcilisTarihi).ThenByDescending(x => x.Id).Skip(sorgu.Atla).Take(sorgu.Al)
            join c in baglam.Cihazlar on i.CihazId equals c.Id
            join m in baglam.Musteriler on c.MusteriId equals m.Id
            join t in baglam.Kullanicilar on i.TeknisyenId equals t.Id into teknisyenler
            from t in teknisyenler.DefaultIfEmpty()
            orderby i.AcilisTarihi descending, i.Id descending
            select new IsEmriListeHamSatiri(
                i.Id, i.IsEmriNo, i.Durum, i.Sonuc, i.AcilisTarihi, i.TeslimTarihi,
                m.Id, m.AdSoyad, c.Id, c.Marka, c.Model, i.TeknisyenId, t == null ? null : t.AdSoyad,
                i.MuayeneUcretiAlinir, i.MuayeneUcreti,
                baglam.KullanilanParcalar.Where(k => k.IsEmriId == i.Id).Sum(k => (decimal?)(k.Adet * k.BirimFiyat)) ?? 0m,
                baglam.IsEmriHizmetleri.Where(h => h.IsEmriId == i.Id).Sum(h => (decimal?)h.Ucret) ?? 0m,
                baglam.Odemeler.Where(o => o.IsEmriId == i.Id && o.Tur != OdemeTuru.Iade).Sum(o => (decimal?)o.Tutar) ?? 0m,
                baglam.Odemeler.Where(o => o.IsEmriId == i.Id && o.Tur == OdemeTuru.Iade).Sum(o => (decimal?)o.Tutar) ?? 0m))
            .AsNoTracking()
            .ToListAsync(ct).ConfigureAwait(false);

        return new IsEmriHamSayfa(satirlar, toplamKayit);
    }

    /// <summary>Detay: iş emri + müşteri/cihaz/kullanıcı adları tek sorguda, IMEI, ham toplamlar ve geçmiş ayrı (toplam 6 sorgu, sabit).</summary>
    public async Task<IsEmriDetayHam?> DetayGetirAsync(int isEmriId, CancellationToken ct = default)
    {
        await using var baglam = await fabrika.CreateDbContextAsync(ct).ConfigureAwait(false);

        var ana = await (
            from i in baglam.IsEmirleri.AsNoTracking()
            where i.Id == isEmriId
            join c in baglam.Cihazlar on i.CihazId equals c.Id
            join m in baglam.Musteriler on c.MusteriId equals m.Id
            join o in baglam.Kullanicilar on i.OlusturanId equals o.Id
            join t in baglam.Kullanicilar on i.TeknisyenId equals t.Id into teknisyenler
            from t in teknisyenler.DefaultIfEmpty()
            join oi in baglam.IsEmirleri on i.OncekiIsEmriId equals oi.Id into oncekiler
            from oi in oncekiler.DefaultIfEmpty()
            select new
            {
                I = i,
                CihazTuru = c.Tur,
                c.Marka,
                c.Model,
                c.SeriNo,
                MusteriAd = m.AdSoyad,
                MusteriTelefon = m.Telefon,
                MusteriId = m.Id,
                TeknisyenAd = t == null ? null : t.AdSoyad,
                OlusturanAd = o.AdSoyad,
                OncekiNo = oi == null ? null : oi.IsEmriNo,
            })
            .SingleOrDefaultAsync(ct).ConfigureAwait(false);

        if (ana is null)
        {
            return null;
        }

        var imei = await baglam.Set<Telefon>().AsNoTracking()
            .Where(t => t.Id == ana.I.CihazId)
            .Select(t => new { t.Imei1, t.Imei2 })
            .SingleOrDefaultAsync(ct).ConfigureAwait(false);

        var parcalar = await (
            from k in baglam.KullanilanParcalar.AsNoTracking()
            where k.IsEmriId == isEmriId
            join p in baglam.Parcalar on k.ParcaId equals p.Id
            orderby k.Id
            select new ParcaSatiri(k.Id, k.ParcaId, p.Ad, k.Adet, k.BirimFiyat, k.GarantiGun, k.EklenmeTarihi, null))
            .ToListAsync(ct).ConfigureAwait(false);

        var hizmetler = await (
            from h in baglam.IsEmriHizmetleri.AsNoTracking()
            where h.IsEmriId == isEmriId
            join hk in baglam.HizmetKalemleri on h.HizmetKalemiId equals hk.Id
            orderby h.Id
            select new HizmetSatiri(h.Id, h.HizmetKalemiId, hk.Ad, h.Ucret, h.GarantiGun, h.EklenmeTarihi, null))
            .ToListAsync(ct).ConfigureAwait(false);

        var odemeler = await (
            from o in baglam.Odemeler.AsNoTracking()
            where o.IsEmriId == isEmriId
            join k in baglam.Kullanicilar on o.KullaniciId equals k.Id
            orderby o.Tarih, o.Id
            select new OdemeSatiri(o.Id, o.Tur, o.Yontem, o.Tutar, o.Tarih, k.AdSoyad, o.Not))
            .ToListAsync(ct).ConfigureAwait(false);

        var gecmis = await (
            from g in baglam.IsEmriDurumGecmisleri.AsNoTracking()
            where g.IsEmriId == isEmriId
            join k in baglam.Kullanicilar on g.KullaniciId equals k.Id
            orderby g.Tarih, g.Id
            select new DurumGecmisiSatiri(g.EskiDurum, g.YeniDurum, k.AdSoyad, g.Tarih, g.YoneticiMudahalesi, g.Neden))
            .ToListAsync(ct).ConfigureAwait(false);

        var x = ana.I;
        return new IsEmriDetayHam(
            x.Id, x.IsEmriNo, x.Durum, x.Sonuc, x.AcilisTarihi, x.TeslimTarihi,
            ana.MusteriId, ana.MusteriAd, ana.MusteriTelefon,
            x.CihazId, ana.CihazTuru, ana.Marka, ana.Model, imei?.Imei1, imei?.Imei2, ana.SeriNo,
            x.TeknisyenId, ana.TeknisyenAd, ana.OlusturanAd,
            x.ArizaSikayeti, x.Aksesuarlar, x.OnDurum, x.KilitHesapOnayi, x.VeriKaybiOnayi,
            x.ArizaTespiti, x.TahminiUcret, x.MuayeneUcretiAlinir, x.MuayeneUcreti,
            x.OncekiIsEmriId, ana.OncekiNo,
            parcalar, hizmetler, odemeler, gecmis,
            x.AiSonucDurumu, x.AiOnerilenKategoriId, x.OnayliKategoriId);
    }

    private static IQueryable<IsEmri> Filtrele(ServisTakipDbContext baglam, IsEmriListeSorgusu s)
    {
        var q = baglam.IsEmirleri.AsNoTracking();

        if (s.Durumlar is { Count: > 0 } durumlar) { q = q.Where(i => durumlar.Contains(i.Durum)); }
        if (s.TeknisyenId is { } tek) { q = q.Where(i => i.TeknisyenId == tek); }
        if (s.SadeceAtanmamis) { q = q.Where(i => i.TeknisyenId == null); }
        if (s.MusteriId is { } mus) { q = q.Where(i => baglam.Cihazlar.Any(c => c.Id == i.CihazId && c.MusteriId == mus)); }
        if (s.AcilisBaslangicUtc is { } bas) { q = q.Where(i => i.AcilisTarihi >= bas); }
        if (s.AcilisBitisUtcHaric is { } bit) { q = q.Where(i => i.AcilisTarihi < bit); }

        if (s.Arama is { } a)
        {
            q = q.Where(i =>
                i.IsEmriNo.Contains(a.IsEmriNo)
                || (a.AdNorm != null && baglam.Cihazlar.Any(c => c.Id == i.CihazId
                    && baglam.Musteriler.Any(m => m.Id == c.MusteriId && m.AramaAdi.Contains(a.AdNorm))))
                || baglam.Cihazlar.Any(c => c.Id == i.CihazId
                    && ((c.SeriNo != null && c.SeriNo.Contains(a.SeriNo))
                        || (a.Imei != null && baglam.Set<Telefon>().Any(t => t.Id == c.Id
                            && ((t.Imei1 != null && t.Imei1.Contains(a.Imei)) || (t.Imei2 != null && t.Imei2.Contains(a.Imei))))))));
        }

        return q;
    }
}
