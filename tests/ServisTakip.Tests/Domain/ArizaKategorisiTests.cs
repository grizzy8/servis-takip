using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

public class ArizaKategorisiTests
{
    [Fact]
    public void Ctor_setsFieldsAndIsActive()
    {
        var kategori = new ArizaKategorisi("  Ekran ", 48);

        Assert.Equal("Ekran", kategori.Ad);
        Assert.Equal(48, kategori.TahminiSureSaat);
        Assert.True(kategori.Aktif);
    }

    [Theory]
    [InlineData("", 24)]
    [InlineData("  ", 24)]
    [InlineData("Ekran", 0)]
    [InlineData("Ekran", -1)]
    public void Ctor_invalidNameOrDuration_throws(string ad, int saat)
    {
        Assert.Throws<DomainKuraliException>(() => new ArizaKategorisi(ad, saat));
    }

    [Fact]
    public void TahminiSureDegistir_nonPositive_throwsAndKeepsValue()
    {
        var kategori = new ArizaKategorisi("Batarya", 12);

        Assert.Throws<DomainKuraliException>(() => kategori.TahminiSureDegistir(0));

        Assert.Equal(12, kategori.TahminiSureSaat);
    }

    [Fact]
    public void PasiflestirAndAktiflestir_toggleActiveFlag()
    {
        var kategori = new ArizaKategorisi("Batarya", 12);

        kategori.Pasiflestir();
        Assert.False(kategori.Aktif);

        kategori.Aktiflestir();
        Assert.True(kategori.Aktif);
    }
}
