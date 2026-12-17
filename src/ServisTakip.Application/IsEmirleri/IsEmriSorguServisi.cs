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

        var toplam = Ucretlendirme.Toplam(ham.Durum, ham.Sonuc, ham.MuayeneUcretiAlinir, ham.MuayeneUcreti, ham.ParcaToplami, ham.HizmetToplami);
        return IsEmriDetayi.Olustur(ham, toplam, Ucretlendirme.NetOdenen(ham.KaporaVeNihai, ham.Iade));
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
