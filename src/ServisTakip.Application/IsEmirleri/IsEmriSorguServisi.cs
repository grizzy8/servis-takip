using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Hesaplama;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>İş emri listesi, filtre ve arama (I4). Toplam ve bakiye, depodan gelen toplamlarla <see cref="Ucretlendirme"/> ile hesaplanır.</summary>
public sealed class IsEmriSorguServisi(IIsEmriSorguDeposu depo)
{
    public const int VarsayilanSayfaBoyutu = 50;
    public const int EnCokSayfaBoyutu = 200;

    public async Task<IsEmriListeSonucu> ListeleAsync(IsEmriListeIstegi istek, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(istek);

        if (istek.BaslangicTarihi is { } bas && istek.BitisTarihi is { } bit && bas > bit)
        {
            throw new DomainKuraliException("Başlangıç tarihi bitiş tarihinden sonra olamaz.");
        }

        if (istek.SadeceAtanmamis && istek.TeknisyenId is not null)
        {
            throw new DomainKuraliException("Teknisyen seçiliyken 'atanmamış' filtresi kullanılamaz.");
        }

        var sayfa = Math.Max(1, istek.Sayfa);
        var boyut = istek.SayfaBoyutu <= 0 ? VarsayilanSayfaBoyutu : Math.Min(istek.SayfaBoyutu, EnCokSayfaBoyutu);

        var sorgu = new IsEmriListeSorgusu(
            Durumlar: istek.Durumlar is { Count: > 0 } ? [.. istek.Durumlar.Distinct()] : null,
            TeknisyenId: istek.TeknisyenId,
            SadeceAtanmamis: istek.SadeceAtanmamis,
            MusteriId: istek.MusteriId,
            AcilisBaslangicUtc: istek.BaslangicTarihi is { } b ? TurkiyeZamani.GunBaslangiciUtc(b) : null,
            AcilisBitisUtcHaric: istek.BitisTarihi is { } e ? TurkiyeZamani.GunBaslangiciUtc(e.AddDays(1)) : null,
            Arama: IsEmriAramaSorgusu.Olustur(istek.Arama),
            Atla: (sayfa - 1) * boyut,
            Al: boyut);

        var ham = await depo.ListeleAsync(sorgu, ct);
        return new IsEmriListeSonucu([.. ham.Satirlar.Select(Hesapla)], ham.ToplamKayit, sayfa, boyut);
    }

    /// <summary>
    /// İş emri detayı. Teknisyen yalnızca kendisine atanan iş emrini görür (D5): liste ile aynı kısıt, burada da uygulanır
    /// ki kimlik bilen biri başkasının iş emrini açamasın.
    /// </summary>
    public async Task<IsEmriDetayi> DetayAsync(int isEmriId, Oturum gorenin, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(gorenin);

        var ham = await depo.DetayGetirAsync(isEmriId, ct) ?? throw new DomainKuraliException("İş emri bulunamadı.");
        if (gorenin.Rol == Rol.Teknisyen && ham.TeknisyenId != gorenin.KullaniciId)
        {
            throw new DomainKuraliException("Teknisyen yalnızca kendisine atanan iş emrini görebilir.");
        }

        var parcaToplami = ham.Parcalar.Sum(p => p.Tutar);
        var hizmetToplami = ham.Hizmetler.Sum(h => h.Ucret);
        var toplam = Ucretlendirme.Toplam(ham.Durum, ham.Sonuc, ham.MuayeneUcretiAlinir, ham.MuayeneUcreti, parcaToplami, hizmetToplami);
        var iade = ham.Odemeler.Where(o => o.Tur == OdemeTuru.Iade).Sum(o => o.Tutar);
        var alinan = ham.Odemeler.Where(o => o.Tur != OdemeTuru.Iade).Sum(o => o.Tutar);

        // GR1: garanti yalnızca onarılarak teslim edilmiş iş emrinde gösterilir.
        var garanti = ham is { Durum: IsEmriDurumu.TeslimEdildi, Sonuc: IsEmriSonucu.Onarildi, TeslimTarihi: not null };
        DateTime? Bitis(int gun) => garanti ? Garanti.Bitis(ham.TeslimTarihi!.Value, gun) : null;

        return IsEmriDetayi.Olustur(
            ham,
            toplam,
            Ucretlendirme.NetOdenen(alinan, iade),
            [.. ham.Parcalar.Select(p => p with { GarantiBitis = Bitis(p.GarantiGun) })],
            [.. ham.Hizmetler.Select(h => h with { GarantiBitis = Bitis(h.GarantiGun) })],
            garanti);
    }

    private static IsEmriListeSatiri Hesapla(IsEmriListeHamSatiri h)
    {
        var toplam = Ucretlendirme.Toplam(h.Durum, h.Sonuc, h.MuayeneUcretiAlinir, h.MuayeneUcreti, h.ParcaToplami, h.HizmetToplami);
        var net = Ucretlendirme.NetOdenen(h.KaporaVeNihai, h.Iade);

        return new IsEmriListeSatiri(
            h.Id, h.IsEmriNo, h.Durum, h.Sonuc, h.AcilisTarihi, h.TeslimTarihi, h.MusteriId, h.MusteriAdSoyad,
            h.CihazId, h.CihazMarka, h.CihazModel, h.TeknisyenId, h.TeknisyenAdSoyad,
            toplam, net, Ucretlendirme.Bakiye(toplam, net));
    }
}
