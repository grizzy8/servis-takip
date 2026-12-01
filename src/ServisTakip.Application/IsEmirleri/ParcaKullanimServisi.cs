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
        IsEmriYetkileri.KalemIslemiYapabilir(yapan, "Parça ekleme ve kaldırma");
        var simdi = zaman.GetUtcNow().UtcDateTime;

        return calistirici.CalistirAsync(isEmriId, kilitli =>
        {
            IsEmriYetkileri.TeknisyenKendiIsEmrinde(kilitli.IsEmri, yapan);
            var kayitlar = kilitli.Kayitlar;

            var parca = kayitlar.ParcaKilitleVeGetir(parcaId)
                ?? throw new DomainKuraliException("Parça bulunamadı.");

            // Domain doğrulamaları ve kapanış kilidi önce; stok düşümü en sonda (hata olursa transaction geri alınır).
            var satir = KullanilanParca.Ekle(kilitli.IsEmri, parca, adet, simdi, IsEmriYetkileri.IslemYapani(yapan, simdi, kilitNedeni));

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
        IsEmriYetkileri.KalemIslemiYapabilir(yapan, "Parça ekleme ve kaldırma");
        var simdi = zaman.GetUtcNow().UtcDateTime;

        return calistirici.CalistirAsync(isEmriId, kilitli =>
        {
            IsEmriYetkileri.TeknisyenKendiIsEmrinde(kilitli.IsEmri, yapan);
            var kayitlar = kilitli.Kayitlar;

            var satir = kilitli.Parcalar.FirstOrDefault(p => p.Id == kullanilanParcaId)
                ?? throw new DomainKuraliException("Parça satırı bu iş emrinde bulunamadı.");

            kilitli.IsEmri.KapanisKilidiniUygula("Parça kaldırıldı", IsEmriYetkileri.IslemYapani(yapan, simdi, kilitNedeni));

            kayitlar.ParcaKilitleVeGetir(satir.ParcaId);
            kayitlar.StokArttir(satir.ParcaId, satir.Adet);
            kayitlar.Ekle(StokHareketi.IsEmriGeriAlma(satir.ParcaId, satir.Adet, isEmriId, yapan.KullaniciId, simdi));
            kayitlar.Kaldir(satir);
            return true;
        }, ct);
    }
}
