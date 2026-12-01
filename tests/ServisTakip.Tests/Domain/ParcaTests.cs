using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

public class ParcaTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    private static Parca Yeni(int kritik = 3) =>
        new("iPhone 13 Ekran", "Ekran", birimFiyat: 1500m, kritikStokEsigi: kritik, varsayilanGarantiGun: 180);

    [Fact]
    public void Ctor_startsWithZeroStockAndIsActive()
    {
        var parca = Yeni();

        Assert.Equal(0, parca.StokMiktari);
        Assert.Equal("Ekran", parca.ParcaTuru);
        Assert.Equal(1500m, parca.BirimFiyat);
        Assert.True(parca.Aktif);
    }

    [Theory]
    [InlineData("", "Ekran", 10, 1, 0)]
    [InlineData("Ad", " ", 10, 1, 0)]
    [InlineData("Ad", "Ekran", -1, 1, 0)]
    [InlineData("Ad", "Ekran", 10, -1, 0)]
    [InlineData("Ad", "Ekran", 10, 1, -1)]
    public void Ctor_invalidValues_throw(string ad, string tur, decimal fiyat, int kritik, int garanti)
    {
        Assert.Throws<DomainKuraliException>(() => new Parca(ad, tur, fiyat, kritik, garanti));
    }

    // --- D6: stok üst sınırı, int taşması yok ---

    [Fact]
    public void StokGirisiYap_hugeAmount_isRejectedInsteadOfOverflowing()
    {
        var parca = Yeni();
        parca.StokGirisiYap(5, 1, Simdi);

        var hata = Assert.Throws<DomainKuraliException>(() => parca.StokGirisiYap(int.MaxValue, 1, Simdi));

        Assert.Contains($"en çok {AlanSinirlari.EnCokStok} adet", hata.Message);
        Assert.Equal(5, parca.StokMiktari);
    }

    [Fact]
    public void StokGirisiYap_reachingExactlyTheLimit_isAllowed_andOneMoreIsRejected()
    {
        var parca = Yeni();

        parca.StokGirisiYap(AlanSinirlari.EnCokStok, 1, Simdi);

        Assert.Equal(AlanSinirlari.EnCokStok, parca.StokMiktari);
        Assert.Throws<DomainKuraliException>(() => parca.StokGirisiYap(1, 1, Simdi));
        Assert.Equal(AlanSinirlari.EnCokStok, parca.StokMiktari);
    }

    [Fact]
    public void StokGirisiYap_twoEntriesThatTogetherExceedTheLimit_secondIsRejected()
    {
        var parca = Yeni();
        parca.StokGirisiYap(AlanSinirlari.EnCokStok - 10, 1, Simdi);

        Assert.Throws<DomainKuraliException>(() => parca.StokGirisiYap(11, 1, Simdi));
    }

    [Fact]
    public void StokDuzeltmesiYap_positiveBeyondLimitOrExtremeValues_areRejectedAndKeepStock()
    {
        var parca = Yeni();
        parca.StokGirisiYap(10, 1, Simdi);

        Assert.Throws<DomainKuraliException>(() => parca.StokDuzeltmesiYap(int.MaxValue, 1, Simdi));
        Assert.Throws<DomainKuraliException>(() => parca.StokDuzeltmesiYap(AlanSinirlari.EnCokStok, 1, Simdi));
        Assert.Throws<DomainKuraliException>(() => parca.StokDuzeltmesiYap(int.MinValue, 1, Simdi));

        Assert.Equal(10, parca.StokMiktari);
    }

    [Fact]
    public void StokGirisiYap_increasesStockAndReturnsPositiveMovement()
    {
        var parca = Yeni();

        var hareket = parca.StokGirisiYap(10, kullaniciId: 1, Simdi, "Tedarikçi teslimi");

        Assert.Equal(10, parca.StokMiktari);
        Assert.Equal(StokHareketTuru.Giris, hareket.Tur);
        Assert.Equal(10, hareket.Miktar);
        Assert.Equal("Tedarikçi teslimi", hareket.Not);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void StokGirisiYap_nonPositive_throwsAndKeepsStock(int miktar)
    {
        var parca = Yeni();

        Assert.Throws<DomainKuraliException>(() => parca.StokGirisiYap(miktar, 1, Simdi));
        Assert.Equal(0, parca.StokMiktari);
    }

    [Fact]
    public void StokDuzeltmesiYap_negativeAdjustment_decreasesStock()
    {
        var parca = Yeni();
        parca.StokGirisiYap(10, 1, Simdi);

        var hareket = parca.StokDuzeltmesiYap(-4, 1, Simdi, "Sayım farkı");

        Assert.Equal(6, parca.StokMiktari);
        Assert.Equal(StokHareketTuru.Duzeltme, hareket.Tur);
        Assert.Equal(-4, hareket.Miktar);
    }

    [Fact]
    public void StokDuzeltmesiYap_belowZero_throwsAndKeepsStock()
    {
        var parca = Yeni();
        parca.StokGirisiYap(2, 1, Simdi);

        Assert.Throws<DomainKuraliException>(() => parca.StokDuzeltmesiYap(-3, 1, Simdi));
        Assert.Equal(2, parca.StokMiktari);
    }

    [Fact]
    public void StokDuzeltmesiYap_zero_throws()
    {
        Assert.Throws<DomainKuraliException>(() => Yeni().StokDuzeltmesiYap(0, 1, Simdi));
    }

    [Fact]
    public void KartBilgisiGuncelle_changesCardButNeverStock()
    {
        var parca = Yeni();
        parca.StokGirisiYap(7, 1, Simdi);

        parca.KartBilgisiGuncelle("iPhone 13 Ekran (muadil)", "Ekran", "A2633", 1200m, 5, 90);

        Assert.Equal("iPhone 13 Ekran (muadil)", parca.Ad);
        Assert.Equal("A2633", parca.UyumluModelNotu);
        Assert.Equal(1200m, parca.BirimFiyat);
        Assert.Equal(5, parca.KritikStokEsigi);
        Assert.Equal(90, parca.VarsayilanGarantiGun);
        Assert.Equal(7, parca.StokMiktari);
    }

    [Theory]
    [InlineData(2, 3, true)]
    [InlineData(3, 3, true)]
    [InlineData(4, 3, false)]
    [InlineData(10, 3, false)]
    public void KritikStoktaMi_isTrueAtOrBelowThreshold(int stok, int esik, bool beklenen)
    {
        var parca = Yeni(esik);
        parca.StokGirisiYap(stok, 1, Simdi);

        Assert.Equal(beklenen, parca.KritikStoktaMi);
    }

    [Fact]
    public void PasiflestirAndAktiflestir_toggleActiveFlag()
    {
        var parca = Yeni();

        parca.Pasiflestir();
        Assert.False(parca.Aktif);

        parca.Aktiflestir();
        Assert.True(parca.Aktif);
    }
}
