using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Hesaplama;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application;

/// <summary>
/// D4: teslimde bakiye, geçişin SONUCUNDAKİ durum ve sonuçla hesaplanır. Geçiş sonucu (örn. İptal) toplamı muayene
/// ücretine indirdiği için, geçişten önceki duruma göre hesaplanan bakiye yanlış çıkar.
/// </summary>
public class IsEmriTeslimBakiyeTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);

    private sealed class SahteCalistirici(KilitliIsEmri kayit) : IKilitliIsEmriCalistirici
    {
        public Task<T> CalistirAsync<T>(int isEmriId, Func<KilitliIsEmri, T> islem, CancellationToken ct = default) =>
            Task.FromResult(islem(kayit));
    }

    /// <summary>Beklemede iş emri: 100 ₺ hizmet, 50 ₺ muayene (alınır), 50 ₺ nihai ödeme.</summary>
    private static (IsEmriIslemServisi Servis, IsEmri IsEmri) Kur(decimal odenen = 50m)
    {
        var isEmri = IsEmri.Ac("2026-000001", 10, 5, "Ekran", true, true, 50m, true, Simdi.AddDays(-3));
        IdAta(isEmri, 100);

        var hizmet = new HizmetKalemi("İşçilik", 100m, 30);
        IdAta(hizmet, 60);
        var satir = IsEmriHizmeti.Ekle(isEmri, hizmet, Simdi.AddDays(-2));
        var odemeler = odenen > 0
            ? new List<Odeme> { Odeme.Olustur(isEmri, OdemeTuru.Nihai, OdemeYontemi.Nakit, odenen, 5, Simdi.AddDays(-1), 0m) }
            : [];

        var kilitli = new KilitliIsEmri(isEmri, [], [satir], odemeler, new SahteKayitlar());
        return (new IsEmriIslemServisi(new SahteCalistirici(kilitli), null!, new SabitZaman(Simdi)), isEmri);
    }

    private static (KilitliIsEmri Kilitli, IsEmri IsEmri) KurKilitli(decimal odenen)
    {
        var isEmri = IsEmri.Ac("2026-000001", 10, 5, "Ekran", true, true, 50m, true, Simdi.AddDays(-3));
        IdAta(isEmri, 100);
        var hizmet = new HizmetKalemi("İşçilik", 100m, 30);
        IdAta(hizmet, 60);
        var satir = IsEmriHizmeti.Ekle(isEmri, hizmet, Simdi.AddDays(-2));
        var odemeler = odenen > 0
            ? new List<Odeme> { Odeme.Olustur(isEmri, OdemeTuru.Nihai, OdemeYontemi.Nakit, odenen, 5, Simdi.AddDays(-1), 0m) }
            : [];
        return (new KilitliIsEmri(isEmri, [], [satir], odemeler, new SahteKayitlar()), isEmri);
    }

    [Fact]
    public void TeslimBakiyesi_beklemedeWithCancelledResult_usesInspectionFeeOnly()
    {
        // Geçiş sonrası toplam = yalnızca muayene (50 ₺); 50 ₺ ödenmiş → bakiye 0. Eski yöntem (geçiş öncesi durum) 100 ₺ toplam,
        // yani 50 ₺ bakiye bulurdu.
        var (kilitli, isEmri) = KurKilitli(odenen: 50m);

        var bakiye = IsEmriIslemServisi.TeslimBakiyesiHesapla(kilitli, IsEmriSonucu.Iptal);

        Assert.Equal(0m, bakiye);
        Assert.Equal(100m, Ucretlendirme.Toplam(isEmri, kilitli.Parcalar, kilitli.Hizmetler));
    }

    [Theory]
    [InlineData(IsEmriSonucu.Iptal, 0, 50)]
    [InlineData(IsEmriSonucu.Onarilamadi, 0, 50)]
    [InlineData(IsEmriSonucu.Onarildi, 50, 50)]
    [InlineData(IsEmriSonucu.Onarildi, 100, 0)]
    public void TeslimBakiyesi_followsTheResultOfTheTransition(IsEmriSonucu sonuc, int odenen, int beklenenBakiye)
    {
        var (kilitli, _) = KurKilitli(odenen);

        Assert.Equal(beklenenBakiye, IsEmriIslemServisi.TeslimBakiyesiHesapla(kilitli, sonuc));
    }

    [Fact]
    public void TeslimBakiyesi_resultNotGiven_fallsBackToCurrentState()
    {
        // Sonuç verilmediyse geçiş zaten "sonuç belirtilmelidir" hatası verir; hesap mevcut durumla yapılır.
        var (kilitli, _) = KurKilitli(odenen: 0m);

        Assert.Equal(100m, IsEmriIslemServisi.TeslimBakiyesiHesapla(kilitli, null));
    }

    [Fact]
    public void TeslimSonucunuOnizle_matchesWhatTheTransitionWillWrite()
    {
        var (_, isEmri) = KurKilitli(0m);

        Assert.Equal(IsEmriSonucu.Iptal, isEmri.TeslimSonucunuOnizle(IsEmriSonucu.Iptal));
        Assert.Null(isEmri.TeslimSonucunuOnizle(null));
    }

    [Fact]
    public async Task Teslim_fromBeklemedeWithCancelledResult_deliversWithManagerReason()
    {
        var (servis, isEmri) = Kur(odenen: 50m);

        await servis.DurumDegistirAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.TeslimEdildi, "Müşteri vazgeçti", IsEmriSonucu.Iptal), Yonetici);

        Assert.Equal((IsEmriDurumu.TeslimEdildi, IsEmriSonucu.Iptal), (isEmri.Durum, isEmri.Sonuc));
    }

    [Fact]
    public async Task Teslim_withoutManagerReason_isStillRefused()
    {
        var (servis, isEmri) = Kur(odenen: 0m);

        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            servis.DurumDegistirAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.TeslimEdildi, null, IsEmriSonucu.Iptal), Yonetici));
        Assert.Equal(IsEmriDurumu.Beklemede, isEmri.Durum);
    }
}
