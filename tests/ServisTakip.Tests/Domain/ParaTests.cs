using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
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
    public void TahminiUcret() => Kontrol(t => YeniIsEmri().ArizaTespitiGir("Ekran kırık", t));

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
