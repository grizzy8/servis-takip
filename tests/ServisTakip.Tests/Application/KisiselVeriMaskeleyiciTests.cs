using ServisTakip.Application.Ai;

namespace ServisTakip.Tests.Application;

/// <summary>A6: AI'ya giden metinde telefon, e-posta ve IMEI kalıpları maskelenir.</summary>
public class KisiselVeriMaskeleyiciTests
{
    [Theory]
    [InlineData("0532 123 45 67")]
    [InlineData("+90 532 123 45 67")]
    [InlineData("+90 (532) 123-45-67")]
    [InlineData("(0532) 123-45-67")]
    [InlineData("05321234567")]
    [InlineData("5321234567")]
    [InlineData("0212 555 00 11")]
    [InlineData("0090 532 123 45 67")]
    public void Maskele_turkishPhoneFormats_areMasked(string telefon)
    {
        var sonuc = KisiselVeriMaskeleyici.Maskele($"Beni {telefon} numarasindan arayin");

        Assert.Equal("Beni [TELEFON] numarasindan arayin", sonuc);
    }

    [Theory]
    [InlineData("ali.veli@gmail.com")]
    [InlineData("a_b+c@sirket.com.tr")]
    [InlineData("AHMET@MAIL.ORG")]
    public void Maskele_email_isMasked(string eposta)
    {
        var sonuc = KisiselVeriMaskeleyici.Maskele($"Mail: {eposta} adresine yazin");

        Assert.Equal("Mail: [E-POSTA] adresine yazin", sonuc);
    }

    [Theory]
    [InlineData("354678901234567")] // 15 hane
    [InlineData("35467890123456")] // 14 hane
    [InlineData("3546789012345678")] // 16 hane
    [InlineData("35-467890-123456-7")]
    [InlineData("35 467890 123456 7")]
    public void Maskele_imeiShapes_areMasked(string imei)
    {
        var sonuc = KisiselVeriMaskeleyici.Maskele($"IMEI {imei} cihazda kayitli");

        Assert.Equal("IMEI [IMEI] cihazda kayitli", sonuc);
    }

    [Fact]
    public void Maskele_veryLongDigitRun_isMaskedAsNumber()
    {
        var sonuc = KisiselVeriMaskeleyici.Maskele("Kart 12345678901234567890 yazdi");

        Assert.Equal("Kart [NUMARA] yazdi", sonuc);
    }

    [Theory]
    [InlineData("iPhone 12 ekrani kirik")]
    [InlineData("3000 mAh batarya sisiyor")]
    [InlineData("128 GB hafiza dolu, %20 indirim istiyor")]
    [InlineData("2 gundur sarj olmuyor")]
    [InlineData("Hata kodu 12345 cikiyor")]
    [InlineData("Model 123456 serisi")]
    [InlineData("Ekran kirildi ve dokunmatik calismiyor")]
    public void Maskele_ordinaryNumbersAndText_areUnchanged(string metin)
    {
        Assert.Equal(metin, KisiselVeriMaskeleyici.Maskele(metin));
    }

    [Fact]
    public void Maskele_mixedText_masksEachKind()
    {
        var sonuc = KisiselVeriMaskeleyici.Maskele(
            "Tel 0532 123 45 67, mail ali@x.com, imei 354678901234567, ekran kirik");

        Assert.Equal("Tel [TELEFON], mail [E-POSTA], imei [IMEI], ekran kirik", sonuc);
    }

    [Fact]
    public void Maskele_emailWithDigits_doesNotLeakAsPhone()
    {
        var sonuc = KisiselVeriMaskeleyici.Maskele("ali05321234567@mail.com yazin");

        Assert.Equal("[E-POSTA] yazin", sonuc);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Maskele_emptyInput_returnsEmpty(string? girdi)
    {
        Assert.Equal(string.Empty, KisiselVeriMaskeleyici.Maskele(girdi));
    }

    [Fact]
    public void Maskele_isIdempotent()
    {
        var bir = KisiselVeriMaskeleyici.Maskele("0532 123 45 67 ve ali@x.com ve 354678901234567");

        Assert.Equal(bir, KisiselVeriMaskeleyici.Maskele(bir));
    }

    [Fact]
    public void Maskele_trimsSurroundingWhitespace()
    {
        Assert.Equal("ekran kirik", KisiselVeriMaskeleyici.Maskele("  ekran kirik \n"));
    }
}
