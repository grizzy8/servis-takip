using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

/// <summary>KullanilanParca, IsEmriHizmeti ve Odeme: anlik kayit (B3), kapanis kilidi (B2), pasif kayit (B1), iade siniri (O3).</summary>
public class AltKayitTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    private static IsEmri AcikIsEmri() =>
        IsEmri.Ac("2026-000001", 10, 1, "Ekran kırık", true, true, 100m, true, Simdi);

    private static IsEmri KapaliIsEmri(IsEmriDurumu hedef)
    {
        var isEmri = AcikIsEmri();
        foreach (var adim in hedef switch
        {
            IsEmriDurumu.Iptal => new[] { IsEmriDurumu.Iptal },
            IsEmriDurumu.Onarilamadi => [IsEmriDurumu.Incelemede, IsEmriDurumu.Onarilamadi],
            _ => [IsEmriDurumu.Incelemede, IsEmriDurumu.OnayBekliyor, IsEmriDurumu.Onarimda, IsEmriDurumu.Hazir],
        })
        {
            if (adim == IsEmriDurumu.OnayBekliyor)
            {
                isEmri.ArizaTespitiGir("Test tespiti", 100m);
            }

            isEmri.DurumDegistir(adim, Rol.Yonetici, 99, Simdi);
        }
        if (hedef == IsEmriDurumu.TeslimEdildi)
        {
            isEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, 99, Simdi, bakiye: 0m);
        }
        return isEmri;
    }

    private static Parca Ekran()
    {
        var parca = new Parca("Ekran", "Ekran", 1500m, 2, 180);
        return parca;
    }

    // --- KullanilanParca ---

    [Fact]
    public void KullanilanParca_Ekle_snapshotsPriceAndWarranty()
    {
        var parca = Ekran();

        var satir = KullanilanParca.Ekle(AcikIsEmri(), parca, adet: 2, Simdi);
        parca.KartBilgisiGuncelle("Ekran", "Ekran", null, 2000m, 2, 365);

        Assert.Equal(1500m, satir.BirimFiyat);
        Assert.Equal(180, satir.GarantiGun);
        Assert.Equal(2, satir.Adet);
        Assert.Equal(3000m, satir.Tutar);
        Assert.Equal(Simdi, satir.EklenmeTarihi);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void KullanilanParca_Ekle_nonPositiveQuantity_throws(int adet)
    {
        Assert.Throws<DomainKuraliException>(() => KullanilanParca.Ekle(AcikIsEmri(), Ekran(), adet, Simdi));
    }

    [Fact]
    public void KullanilanParca_Ekle_inactivePart_throws()
    {
        var parca = Ekran();
        parca.Pasiflestir();

        Assert.Throws<DomainKuraliException>(() => KullanilanParca.Ekle(AcikIsEmri(), parca, 1, Simdi));
    }

    [Theory]
    [InlineData(IsEmriDurumu.Iptal)]
    [InlineData(IsEmriDurumu.Onarilamadi)]
    [InlineData(IsEmriDurumu.TeslimEdildi)]
    public void KullanilanParca_Ekle_closedOrder_throws(IsEmriDurumu durum)
    {
        Assert.Throws<DomainKuraliException>(() => KullanilanParca.Ekle(KapaliIsEmri(durum), Ekran(), 1, Simdi));
    }

    [Fact]
    public void KapanisKilidiniUygula_openOrder_doesNotThrowAndRecordsNothing()
    {
        var isEmri = AcikIsEmri();

        isEmri.KapanisKilidiniUygula("Parça eklendi");

        Assert.Empty(isEmri.KilitMudahaleleri);
    }

    // --- IsEmriHizmeti ---

    [Fact]
    public void IsEmriHizmeti_Ekle_usesCatalogDefaultsAndSnapshotsThem()
    {
        var hizmet = new HizmetKalemi("Ekran değişimi işçiliği", 300m, 90);

        var satir = IsEmriHizmeti.Ekle(AcikIsEmri(), hizmet, Simdi);
        hizmet.Guncelle("Ekran değişimi işçiliği", 500m, 30);

        Assert.Equal(300m, satir.Ucret);
        Assert.Equal(90, satir.GarantiGun);
    }

    [Fact]
    public void IsEmriHizmeti_Ekle_explicitFee_overridesDefault()
    {
        var hizmet = new HizmetKalemi("Yazılım yükleme", 100m, 0);

        var satir = IsEmriHizmeti.Ekle(AcikIsEmri(), hizmet, Simdi, ucret: 150m);

        Assert.Equal(150m, satir.Ucret);
        Assert.Equal(0, satir.GarantiGun);
    }

    [Fact]
    public void IsEmriHizmeti_UcretDegistir_withAnotherOrder_isRejectedAndChangesNothing()
    {
        var kendi = AcikIsEmri();
        TestYardimcilari.IdAta(kendi, 100);
        var baskasi = AcikIsEmri();
        TestYardimcilari.IdAta(baskasi, 200);
        var satir = IsEmriHizmeti.Ekle(kendi, new HizmetKalemi("İşçilik", 100m, 0), Simdi);

        var hata = Assert.Throws<DomainKuraliException>(() => satir.UcretDegistir(baskasi, 250m));

        Assert.Contains("bu iş emrine ait değil", hata.Message);
        Assert.Equal(100m, satir.Ucret);
    }

    [Fact]
    public void IsEmriHizmeti_UcretDegistir_changesFeeOnOpenOrder_andRejectsNegative()
    {
        var isEmri = AcikIsEmri();
        var satir = IsEmriHizmeti.Ekle(isEmri, new HizmetKalemi("İşçilik", 100m, 30), Simdi);

        satir.UcretDegistir(isEmri, 250m);
        Assert.Equal(250m, satir.Ucret);

        Assert.Throws<DomainKuraliException>(() => satir.UcretDegistir(isEmri, -1m));
        Assert.Equal(250m, satir.Ucret);
    }

    [Fact]
    public void IsEmriHizmeti_Ekle_inactiveService_throws()
    {
        var hizmet = new HizmetKalemi("Eski", 100m, 0);
        hizmet.Pasiflestir();

        Assert.Throws<DomainKuraliException>(() => IsEmriHizmeti.Ekle(AcikIsEmri(), hizmet, Simdi));
    }

    [Fact]
    public void IsEmriHizmeti_Ekle_closedOrder_throws()
    {
        var hizmet = new HizmetKalemi("İşçilik", 100m, 0);

        Assert.Throws<DomainKuraliException>(() => IsEmriHizmeti.Ekle(KapaliIsEmri(IsEmriDurumu.Iptal), hizmet, Simdi));
    }

    // --- Odeme ---

    [Fact]
    public void Odeme_Olustur_storesAllFields()
    {
        var odeme = Odeme.Olustur(AcikIsEmri(), OdemeTuru.Kapora, OdemeYontemi.Nakit, 200m, 1, Simdi, mevcutNetOdenen: 0m, not: "Ön ödeme");

        Assert.Equal(OdemeTuru.Kapora, odeme.Tur);
        Assert.Equal(OdemeYontemi.Nakit, odeme.Yontem);
        Assert.Equal(200m, odeme.Tutar);
        Assert.Equal("Ön ödeme", odeme.Not);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Odeme_Olustur_nonPositiveAmount_throws(double tutar)
    {
        Assert.Throws<DomainKuraliException>(() =>
            Odeme.Olustur(AcikIsEmri(), OdemeTuru.Nihai, OdemeYontemi.Kart, (decimal)tutar, 1, Simdi, 0m));
    }

    [Fact]
    public void Odeme_Olustur_refundBeyondNetPaid_throws()
    {
        Assert.Throws<DomainKuraliException>(() =>
            Odeme.Olustur(AcikIsEmri(), OdemeTuru.Iade, OdemeYontemi.Nakit, 150.01m, 1, Simdi, mevcutNetOdenen: 150m));
    }

    [Fact]
    public void Odeme_Olustur_refundUpToNetPaid_isAccepted()
    {
        var odeme = Odeme.Olustur(AcikIsEmri(), OdemeTuru.Iade, OdemeYontemi.Nakit, 150m, 1, Simdi, mevcutNetOdenen: 150m);

        Assert.Equal(150m, odeme.Tutar);
    }

    [Theory]
    [InlineData(IsEmriDurumu.Iptal)]
    [InlineData(IsEmriDurumu.Onarilamadi)]
    [InlineData(IsEmriDurumu.TeslimEdildi)]
    public void Odeme_Olustur_isAllowedEvenOnClosedOrders(IsEmriDurumu durum)
    {
        var odeme = Odeme.Olustur(KapaliIsEmri(durum), OdemeTuru.Nihai, OdemeYontemi.Havale, 50m, 1, Simdi, 0m);

        Assert.Equal(50m, odeme.Tutar);
    }

    [Fact]
    public void Odeme_Olustur_nonUtcDate_throws()
    {
        Assert.Throws<DomainKuraliException>(() =>
            Odeme.Olustur(AcikIsEmri(), OdemeTuru.Nihai, OdemeYontemi.Nakit, 10m, 1, DateTime.Now, 0m));
    }

    // --- HizmetKalemi / KategoriParcaEslemesi ---

    [Theory]
    [InlineData("", 10, 0)]
    [InlineData("Ad", -1, 0)]
    [InlineData("Ad", 10, -1)]
    public void HizmetKalemi_invalidValues_throw(string ad, double ucret, int garanti)
    {
        Assert.Throws<DomainKuraliException>(() => new HizmetKalemi(ad, (decimal)ucret, garanti));
    }

    [Fact]
    public void KategoriParcaEslemesi_requiresPartType()
    {
        var esleme = new KategoriParcaEslemesi(3, " Ekran ");

        Assert.Equal(3, esleme.ArizaKategorisiId);
        Assert.Equal("Ekran", esleme.ParcaTuru);
        Assert.Throws<DomainKuraliException>(() => new KategoriParcaEslemesi(3, " "));
    }
}
