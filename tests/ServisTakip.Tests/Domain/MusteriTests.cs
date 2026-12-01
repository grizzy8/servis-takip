using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

public class MusteriTests
{
    private static Musteri Yeni(string ad = "Işık Çelik", string telefon = "0532 123 45 67") =>
        new(ad, telefon);

    [Fact]
    public void Ctor_derivesNormalizedFieldsFromSources()
    {
        var musteri = Yeni();

        Assert.Equal("Işık Çelik", musteri.AdSoyad);
        Assert.Equal("0532 123 45 67", musteri.Telefon);
        Assert.Equal("5321234567", musteri.TelefonNorm);
        Assert.Equal("isik celik", musteri.AramaAdi);
        Assert.True(musteri.Aktif);
    }

    [Fact]
    public void AdSoyadDegistir_recomputesSearchName()
    {
        var musteri = Yeni();

        musteri.AdSoyadDegistir("İSMAİL ÖZ");

        Assert.Equal("İSMAİL ÖZ", musteri.AdSoyad);
        Assert.Equal("ismail oz", musteri.AramaAdi);
    }

    [Fact]
    public void TelefonDegistir_recomputesNormalizedPhone()
    {
        var musteri = Yeni();

        musteri.TelefonDegistir("+90 505 999 88 77");

        Assert.Equal("+90 505 999 88 77", musteri.Telefon);
        Assert.Equal("5059998877", musteri.TelefonNorm);
    }

    [Theory]
    [InlineData("", "0532 123 45 67")]
    [InlineData("  ", "0532 123 45 67")]
    [InlineData("Ali", "")]
    [InlineData("Ali", "abc")]
    public void Ctor_blankNameOrPhoneWithoutDigits_throws(string ad, string telefon)
    {
        Assert.Throws<DomainKuraliException>(() => new Musteri(ad, telefon));
    }

    [Fact]
    public void AdSoyadDegistir_blank_throwsAndKeepsOldValue()
    {
        var musteri = Yeni();

        Assert.Throws<DomainKuraliException>(() => musteri.AdSoyadDegistir(" "));

        Assert.Equal("Işık Çelik", musteri.AdSoyad);
        Assert.Equal("isik celik", musteri.AramaAdi);
    }

    [Fact]
    public void TelefonDegistir_withoutDigits_throwsAndKeepsOldValue()
    {
        var musteri = Yeni();

        Assert.Throws<DomainKuraliException>(() => musteri.TelefonDegistir("yok"));

        Assert.Equal("5321234567", musteri.TelefonNorm);
    }

    [Fact]
    public void PasiflestirAndAktiflestir_toggleActiveFlag()
    {
        var musteri = Yeni();

        musteri.Pasiflestir();
        Assert.False(musteri.Aktif);

        musteri.Aktiflestir();
        Assert.True(musteri.Aktif);
    }

    [Fact]
    public void EpostaVeNotGuncelle_trimsAndTreatsBlankAsNull()
    {
        var musteri = Yeni();

        musteri.IletisimNotuGuncelle("  a@b.com ", " VIP ");
        Assert.Equal("a@b.com", musteri.Eposta);
        Assert.Equal("VIP", musteri.Not);

        musteri.IletisimNotuGuncelle("  ", null);
        Assert.Null(musteri.Eposta);
        Assert.Null(musteri.Not);
    }
}
