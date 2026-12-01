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
