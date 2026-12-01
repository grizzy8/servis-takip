using ServisTakip.Application.Musteriler;

namespace ServisTakip.Tests.Application;

public class MusteriAramaSorgusuTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Olustur_blank_meansAll(string? girdi)
    {
        Assert.Equal(MusteriAramaTuru.Hepsi, MusteriAramaSorgusu.Olustur(girdi).Tur);
    }

    [Theory]
    [InlineData("0532 123 45 67", "5321234567")]
    [InlineData("+90 532 123 45 67", "5321234567")]
    [InlineData("5321234567", "5321234567")]
    [InlineData("0532", "532")]
    [InlineData("532-12", "53212")]
    public void Olustur_noLetters_isPhoneSearchWithNormalizedDigits(string girdi, string beklenen)
    {
        var sorgu = MusteriAramaSorgusu.Olustur(girdi);

        Assert.Equal(MusteriAramaTuru.Telefon, sorgu.Tur);
        Assert.Equal(beklenen, sorgu.Deger);
    }

    [Theory]
    [InlineData("IŞIK", "isik")]
    [InlineData("  Ayşe Yılmaz ", "ayse yilmaz")]
    [InlineData("ali 5", "ali 5")]
    public void Olustur_withLetters_isNameSearchWithTurkishInsensitiveForm(string girdi, string beklenen)
    {
        var sorgu = MusteriAramaSorgusu.Olustur(girdi);

        Assert.Equal(MusteriAramaTuru.Ad, sorgu.Tur);
        Assert.Equal(beklenen, sorgu.Deger);
    }

    [Theory]
    [InlineData("---")]
    [InlineData("+ ()")]
    public void Olustur_symbolsOnly_meansAllInsteadOfEmptyPhoneSearch(string girdi)
    {
        Assert.Equal(MusteriAramaTuru.Hepsi, MusteriAramaSorgusu.Olustur(girdi).Tur);
    }
}
