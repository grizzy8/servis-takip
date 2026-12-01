using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>
/// İş emrine hizmet (işçilik) ekleme, ücretini düzenleme ve kaldırma (H2, B2, B3, B5). Her işlem iş emri
/// satırı kilitliyken tek transaction'da yapılır; kilitli (kapanmış) iş emrinde yalnızca Yönetici, neden girerek.
/// </summary>
public sealed class HizmetKullanimServisi(IKilitliIsEmriCalistirici calistirici, TimeProvider zaman)
{
    private const string IslemAdi = "Hizmet ekleme, ücret değiştirme ve kaldırma";

    /// <param name="ucret">Boşsa katalogdaki varsayılan ücret kullanılır; iş emrinde düzenlenebilir (H2).</param>
    /// <param name="kilitNedeni">Yalnızca kilitli iş emrinde Yönetici'nin zorunlu nedeni (B2).</param>
    public Task<IsEmriHizmeti> HizmetEkleAsync(
        int isEmriId, int hizmetKalemiId, Oturum yapan, decimal? ucret = null, string? kilitNedeni = null, CancellationToken ct = default)
    {
        IsEmriYetkileri.KalemIslemiYapabilir(yapan, IslemAdi);
        var simdi = zaman.GetUtcNow().UtcDateTime;

        return calistirici.CalistirAsync(isEmriId, kilitli =>
        {
            IsEmriYetkileri.TeknisyenKendiIsEmrinde(kilitli.IsEmri, yapan);

            var hizmet = kilitli.Kayitlar.HizmetKalemiGetir(hizmetKalemiId)
                ?? throw new DomainKuraliException("Hizmet kalemi bulunamadı.");

            var satir = IsEmriHizmeti.Ekle(kilitli.IsEmri, hizmet, simdi, ucret, IsEmriYetkileri.IslemYapani(yapan, simdi, kilitNedeni));
            kilitli.Kayitlar.Ekle(satir);
            return satir;
        }, ct);
    }

    public Task<IsEmriHizmeti> HizmetUcretiDegistirAsync(
        int isEmriId, int isEmriHizmetiId, decimal yeniUcret, Oturum yapan, string? kilitNedeni = null, CancellationToken ct = default)
    {
        IsEmriYetkileri.KalemIslemiYapabilir(yapan, IslemAdi);
        var simdi = zaman.GetUtcNow().UtcDateTime;

        return calistirici.CalistirAsync(isEmriId, kilitli =>
        {
            IsEmriYetkileri.TeknisyenKendiIsEmrinde(kilitli.IsEmri, yapan);
            var satir = SatiriBul(kilitli, isEmriHizmetiId);

            satir.UcretDegistir(kilitli.IsEmri, yeniUcret, IsEmriYetkileri.IslemYapani(yapan, simdi, kilitNedeni));
            return satir;
        }, ct);
    }

    public Task HizmetKaldirAsync(
        int isEmriId, int isEmriHizmetiId, Oturum yapan, string? kilitNedeni = null, CancellationToken ct = default)
    {
        IsEmriYetkileri.KalemIslemiYapabilir(yapan, IslemAdi);
        var simdi = zaman.GetUtcNow().UtcDateTime;

        return calistirici.CalistirAsync(isEmriId, kilitli =>
        {
            IsEmriYetkileri.TeknisyenKendiIsEmrinde(kilitli.IsEmri, yapan);
            var satir = SatiriBul(kilitli, isEmriHizmetiId);

            kilitli.IsEmri.KapanisKilidiniUygula("Hizmet kaldırıldı", IsEmriYetkileri.IslemYapani(yapan, simdi, kilitNedeni));
            kilitli.Kayitlar.Kaldir(satir);
            return true;
        }, ct);
    }

    private static IsEmriHizmeti SatiriBul(KilitliIsEmri kilitli, int isEmriHizmetiId) =>
        kilitli.Hizmetler.FirstOrDefault(h => h.Id == isEmriHizmetiId)
        ?? throw new DomainKuraliException("Hizmet satırı bu iş emrinde bulunamadı.");
}
