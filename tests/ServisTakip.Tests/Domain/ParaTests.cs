using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Hesaplama;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

/// <summary>
/// Para alanları numeric(12,2): 2 ondalıktan fazlası ve makul üst sınırın ötesi reddedilir; böylece bellekteki değer ile
/// veritabanından okunan değer ayrışmaz (yuvarlanan kuruş bakiye == 0 kontrolünü bozmaz).
/// </summary>
public class ParaTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static IsEmri YeniIsEmri(decimal muayene = 0m) =>
        IsEmri.Ac("2026-000001", 10, 5, "Ekran", true, true, muayene, false, Simdi);

    private static void Kontrol(Action<decimal> olustur)
    {
        olustur(0m);
        olustur(10.99m);
        olustur(10.990m); // ölçek 3 ama değer 2 ondalığa sığıyor
        olustur(Guard_EnCok);

        var ondalik = Assert.Throws<DomainKuraliException>(() => olustur(10.999m));
        Assert.Contains("en çok 2 ondalık", ondalik.Message);
        Assert.Throws<DomainKuraliException>(() => olustur(0.001m));

        var ustSinir = Assert.Throws<DomainKuraliException>(() => olustur(Guard_EnCok + 0.01m));
        Assert.Contains("en çok", ustSinir.Message);
        Assert.Throws<DomainKuraliException>(() => olustur(decimal.MaxValue));

        var negatif = Assert.Throws<DomainKuraliException>(() => olustur(-0.01m));
        Assert.Contains("negatif", negatif.Message);
    }

    private const decimal Guard_EnCok = 10_000_000m;

    [Fact]
    public void ParcaBirimFiyati() => Kontrol(f => _ = new Parca("Ekran", "Ekran", f, 1, 30));

    [Fact]
    public void ParcaKartGuncelleme() => Kontrol(f => new Parca("Ekran", "Ekran", 1m, 1, 30).KartBilgisiGuncelle("Ekran", "Ekran", null, f, 1, 30));

    [Fact]
    public void HizmetVarsayilanUcreti() => Kontrol(u => _ = new HizmetKalemi("İşçilik", u, 30));

    [Fact]
    public void HizmetGuncelleme() => Kontrol(u => new HizmetKalemi("İşçilik", 1m, 30).Guncelle("İşçilik", u, 30));

    [Fact]
    public void IsEmriHizmetiEklemeUcreti() =>
        Kontrol(u => IsEmriHizmeti.Ekle(YeniIsEmri(), new HizmetKalemi("İşçilik", 1m, 30), Simdi, u));

    [Fact]
    public void IsEmriHizmetiUcretDegistirme()
    {
        var isEmri = YeniIsEmri();
        var satir = IsEmriHizmeti.Ekle(isEmri, new HizmetKalemi("İşçilik", 1m, 30), Simdi);

        Kontrol(u => satir.UcretDegistir(isEmri, u));
    }

    [Fact]
    public void KatalogUcretiIsEmriSatirinaOlduguGibiGecer() =>
        Assert.Equal(300m, IsEmriHizmeti.Ekle(YeniIsEmri(), new HizmetKalemi("İşçilik", 300m, 30), Simdi).Ucret);

    [Fact]
    public void MuayeneUcretiAcilista() => Kontrol(m => _ = YeniIsEmri(m));

    [Fact]
    public void MuayeneUcretiDegisikligi() =>
        Kontrol(m => YeniIsEmri().DurumDegistir(
            IsEmriDurumu.Iptal, Rol.Yonetici, 1, Simdi, "test", null, null, new MuayeneDegisikligi(m, true)));

    [Fact]
    public void TahminiUcret()
    {
        var isEmri = YeniIsEmri();
        isEmri.DurumDegistir(IsEmriDurumu.Incelemede, Rol.Yonetici, 1, Simdi);

        Kontrol(t => isEmri.ArizaTespitiGir("Ekran kırık", t));
    }

    [Fact]
    public void OdemeTutari()
    {
        var isEmri = YeniIsEmri();

        // Ödeme tutarı > 0 olmalı; 0 başka kuraldan reddedilir, bu yüzden sıfır dışındaki sınırlar denenir.
        Odeme.Olustur(isEmri, OdemeTuru.Kapora, OdemeYontemi.Nakit, 10.99m, 1, Simdi, 0m);
        Odeme.Olustur(isEmri, OdemeTuru.Kapora, OdemeYontemi.Nakit, Guard_EnCok, 1, Simdi, 0m);

        var ondalik = Assert.Throws<DomainKuraliException>(() =>
            Odeme.Olustur(isEmri, OdemeTuru.Kapora, OdemeYontemi.Nakit, 10.999m, 1, Simdi, 0m));
        Assert.Contains("en çok 2 ondalık", ondalik.Message);
        Assert.Throws<DomainKuraliException>(() =>
            Odeme.Olustur(isEmri, OdemeTuru.Kapora, OdemeYontemi.Nakit, Guard_EnCok + 0.01m, 1, Simdi, 0m));
        Assert.Throws<DomainKuraliException>(() =>
            Odeme.Olustur(isEmri, OdemeTuru.Kapora, OdemeYontemi.Nakit, 0m, 1, Simdi, 0m));
    }

    [Fact]
    public void RejectedValueLeavesExistingStateUntouched()
    {
        var parca = new Parca("Ekran", "Ekran", 100m, 1, 30);

        Assert.Throws<DomainKuraliException>(() => parca.KartBilgisiGuncelle("Yeni ad", "Ekran", null, 10.999m, 1, 30));

        Assert.Equal((100m, "Ekran"), (parca.BirimFiyat, parca.Ad));
    }
}

/// <summary>Garanti süresi (gün) üst sınırı: katalogdaki yazım hatası (örn. 9999999) sonradan iş emri açarken patlamasın.</summary>
public class GarantiSinirTests
{
    private static readonly DateTime Teslim = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static void Kontrol(Action<int> olustur)
    {
        olustur(0);
        olustur(AlanSinirlari.EnCokGarantiGun);

        var fazla = Assert.Throws<DomainKuraliException>(() => olustur(AlanSinirlari.EnCokGarantiGun + 1));
        Assert.Contains($"en çok {AlanSinirlari.EnCokGarantiGun} gün", fazla.Message);
        Assert.Throws<DomainKuraliException>(() => olustur(9999999));
        Assert.Throws<DomainKuraliException>(() => olustur(int.MaxValue));
        Assert.Throws<DomainKuraliException>(() => olustur(-1));
    }

    [Fact]
    public void ParcaVarsayilanGarantisi() => Kontrol(g => _ = new Parca("Ekran", "Ekran", 10m, 1, g));

    [Fact]
    public void ParcaKartGuncelleme() =>
        Kontrol(g => new Parca("Ekran", "Ekran", 10m, 1, 30).KartBilgisiGuncelle("Ekran", "Ekran", null, 10m, 1, g));

    [Fact]
    public void HizmetVarsayilanGarantisi() => Kontrol(g => _ = new HizmetKalemi("İşçilik", 10m, g));

    [Fact]
    public void HizmetGuncelleme() => Kontrol(g => new HizmetKalemi("İşçilik", 10m, 30).Guncelle("İşçilik", 10m, g));

    [Fact]
    public void Bitis_atLimitWorks_beyondLimitIsARuleErrorNotAnArgumentError()
    {
        Assert.Equal(Teslim.AddDays(3650), Garanti.Bitis(Teslim, AlanSinirlari.EnCokGarantiGun));

        var hata = Assert.Throws<DomainKuraliException>(() => Garanti.Bitis(Teslim, int.MaxValue));
        Assert.Contains("en çok 3650 gün", hata.Message);
        Assert.Throws<DomainKuraliException>(() => Garanti.Kapsamda(Teslim, 9999999, Teslim.AddDays(1)));
    }

    [Fact]
    public void Bitis_zeroOrNegativeMeansNoWarranty()
    {
        Assert.Null(Garanti.Bitis(Teslim, 0));
        Assert.Null(Garanti.Bitis(Teslim, -5));
    }
}
