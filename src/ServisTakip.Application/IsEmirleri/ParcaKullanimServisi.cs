using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>
/// İş emrine parça ekleme ve kaldırma (P3, P4, B2, B3, B5). Her işlem iş emri satırı kilitliyken, tek
/// transaction'da yapılır: kapanış kilidi, stok düşümü/iadesi, satır ve stok hareketi birlikte yazılır ya da
/// hiçbiri yazılmaz. Kısmi kaldırma yoktur; satır silinip yeni adetle yeniden eklenir.
/// </summary>
public sealed class ParcaKullanimServisi(IKilitliIsEmriCalistirici calistirici, TimeProvider zaman)
{
    /// <param name="kilitNedeni">Yalnızca kilitli (kapanmış) iş emrinde Yönetici'nin zorunlu nedeni (B2).</param>
    public Task<KullanilanParca> ParcaEkleAsync(
        int isEmriId, int parcaId, int adet, Oturum yapan, string? kilitNedeni = null, CancellationToken ct = default)
    {
        YetkiKontrolu(yapan);
        var simdi = zaman.GetUtcNow().UtcDateTime;

        return calistirici.CalistirAsync(isEmriId, kilitli =>
        {
            TeknisyenKendiIsEmrindeMi(kilitli.IsEmri, yapan);
            var kayitlar = kilitli.Kayitlar;

            var parca = kayitlar.ParcaKilitleVeGetir(parcaId)
                ?? throw new DomainKuraliException("Parça bulunamadı.");

            // Domain doğrulamaları ve kapanış kilidi önce; stok düşümü en sonda (hata olursa transaction geri alınır).
            var satir = KullanilanParca.Ekle(kilitli.IsEmri, parca, adet, simdi, IslemYapani(yapan, simdi, kilitNedeni));

            if (!kayitlar.StokDus(parcaId, adet))
            {
                throw new DomainKuraliException(
                    $"Stok yetersiz: {parca.Ad} (istenen {adet}). İş emrini 'Parça Bekliyor' durumuna alabilirsiniz.");
            }

            kayitlar.Ekle(satir);
            kayitlar.Ekle(StokHareketi.IsEmriKullanim(parcaId, adet, isEmriId, yapan.KullaniciId, simdi));
            return satir;
        }, ct);
    }

    public Task ParcaKaldirAsync(
        int isEmriId, int kullanilanParcaId, Oturum yapan, string? kilitNedeni = null, CancellationToken ct = default)
    {
        YetkiKontrolu(yapan);
        var simdi = zaman.GetUtcNow().UtcDateTime;

        return calistirici.CalistirAsync(isEmriId, kilitli =>
        {
            TeknisyenKendiIsEmrindeMi(kilitli.IsEmri, yapan);
            var kayitlar = kilitli.Kayitlar;

            var satir = kilitli.Parcalar.FirstOrDefault(p => p.Id == kullanilanParcaId)
                ?? throw new DomainKuraliException("Parça satırı bu iş emrinde bulunamadı.");

            kilitli.IsEmri.KapanisKilidiKontrolu("Parça kaldırıldı", IslemYapani(yapan, simdi, kilitNedeni));

            kayitlar.ParcaKilitleVeGetir(satir.ParcaId);
            kayitlar.StokArttir(satir.ParcaId, satir.Adet);
            kayitlar.Ekle(StokHareketi.IsEmriGeriAlma(satir.ParcaId, satir.Adet, isEmriId, yapan.KullaniciId, simdi));
            kayitlar.Kaldir(satir);
            return true;
        }, ct);
    }

    private static void YetkiKontrolu(Oturum yapan)
    {
        ArgumentNullException.ThrowIfNull(yapan);

        if (yapan.Rol is not (Rol.Teknisyen or Rol.Yonetici))
        {
            throw new DomainKuraliException("Parça ekleme ve kaldırma yalnızca Teknisyen veya Yönetici tarafından yapılır.");
        }
    }

    private static void TeknisyenKendiIsEmrindeMi(IsEmri isEmri, Oturum yapan)
    {
        if (yapan.Rol == Rol.Teknisyen && isEmri.TeknisyenId != yapan.KullaniciId)
        {
            throw new DomainKuraliException("Teknisyen yalnızca kendisine atanan iş emrinde parça işlemi yapabilir.");
        }
    }

    private static IslemYapan IslemYapani(Oturum yapan, DateTime simdi, string? kilitNedeni) =>
        new(yapan.Rol, yapan.KullaniciId, simdi, kilitNedeni);
}
