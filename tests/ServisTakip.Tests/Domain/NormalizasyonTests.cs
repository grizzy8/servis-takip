using ServisTakip.Domain.Normalizasyon;

namespace ServisTakip.Tests.Domain;

public class NormalizasyonTests
{
    // docs/veri-modeli.md §8: Telefon
    [Theory]
    [InlineData("0532 123 45 67", "5321234567")]
    [InlineData("+90 532 123 45 67", "5321234567")]
    [InlineData("0090 532 123 45 67", "5321234567")]
    [InlineData("5321234567", "5321234567")]
    [InlineData("(0532) 123-45-67", "5321234567")]
    [InlineData("0212 555 00 11", "2125550011")]
    [InlineData("+90 0532 123 45 67", "5321234567")]
    [InlineData("0090 0532 123 45 67", "5321234567")]
    [InlineData("90 0532 123 45 67", "5321234567")]
    [InlineData("+90 (0532) 123-45-67", "5321234567")]
    public void Telefon_turkishFormats_normalizeToTenDigits(string girdi, string beklenen)
    {
        Assert.Equal(beklenen, Normalizer.Telefon(girdi));
    }

    [Theory]
    [InlineData("+44 7911 123456", "447911123456")]
    [InlineData("0044 7911 123456", "447911123456")]
    [InlineData("12345", "12345")]
    public void Telefon_foreignOrShortNumbers_areKeptAsDigits(string girdi, string beklenen)
    {
        Assert.Equal(beklenen, Normalizer.Telefon(girdi));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    public void Telefon_withoutDigits_returnsEmpty(string? girdi)
    {
        Assert.Equal(string.Empty, Normalizer.Telefon(girdi));
    }

    [Fact]
    public void Telefon_differentWritingsOfSameNumber_areEqual()
    {
        var yazimlar = new[] { "0532 123 45 67", "+90 532 123 45 67", "0090 532 123 45 67", "5321234567" };

        Assert.Single(yazimlar.Select(Normalizer.Telefon).Distinct());
    }

    // IMEI: yalnizca rakam
    [Theory]
    [InlineData("35-209900-176148-1", "352099001761481")]
    [InlineData(" 352099001761481 ", "352099001761481")]
    public void Imei_keepsOnlyDigits(string girdi, string beklenen)
    {
        Assert.Equal(beklenen, Normalizer.Imei(girdi));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("---")]
    public void Imei_withoutDigits_returnsNull(string? girdi)
    {
        Assert.Null(Normalizer.Imei(girdi));
    }

    // Seri no: trim + buyuk harf
    [Theory]
    [InlineData("  c02xk1abc  ", "C02XK1ABC")]
    [InlineData("sn-12ab", "SN-12AB")]
    public void SeriNo_trimsAndUppercases(string girdi, string beklenen)
    {
        Assert.Equal(beklenen, Normalizer.SeriNo(girdi));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SeriNo_blank_returnsNull(string? girdi)
    {
        Assert.Null(Normalizer.SeriNo(girdi));
    }

    // AramaAdi: Turkce-duyarsiz arama hali
    [Theory]
    [InlineData("IŞIK", "isik")]
    [InlineData("ışık", "isik")]
    [InlineData("İSMAİL", "ismail")]
    [InlineData("Şükrü Öztürk", "sukru ozturk")]
    [InlineData("Çağlar Ğ", "caglar g")]
    [InlineData("ÇĞİÖŞÜ", "cgiosu")]
    [InlineData("çğıöşü", "cgiosu")]
    [InlineData("  Ali Veli  ", "ali veli")]
    [InlineData("Hâlil", "halil")]
    [InlineData("Dûriye Mîna Kâzım", "duriye mina kazim")]
    [InlineData("İSMAIL", "ismail")]
    [InlineData("i̇smail", "ismail")]
    [InlineData("Şükrü Özturk", "sukru ozturk")]
    [InlineData("Çağlar", "caglar")]
    public void AramaAdi_foldsTurkishLetters(string girdi, string beklenen)
    {
        Assert.Equal(beklenen, Normalizer.AramaAdi(girdi));
    }

    [Fact]
    public void AramaAdi_precomposedAndDecomposedForms_areEqual()
    {
        Assert.Equal(Normalizer.AramaAdi("İsmail Şükrü"), Normalizer.AramaAdi("İsmail Şükrü"));
        Assert.Equal(Normalizer.AramaAdi("Hâlil"), Normalizer.AramaAdi("Halil"));
    }

    [Fact]
    public void AramaAdi_isikAndIsik_matchEachOtherRegardlessOfCase()
    {
        Assert.Equal(Normalizer.AramaAdi("IŞIK"), Normalizer.AramaAdi("ışık"));
        Assert.Equal(Normalizer.AramaAdi("Işık"), Normalizer.AramaAdi("İŞİK"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void AramaAdi_blank_returnsEmpty(string? girdi)
    {
        Assert.Equal(string.Empty, Normalizer.AramaAdi(girdi));
    }

    // Kullanici adi: kucuk harf
    [Theory]
    [InlineData("  Ahmet.Y ", "ahmet.y")]
    [InlineData("ISIK_1", "isik_1")]
    public void KullaniciAdi_trimsAndLowercases(string girdi, string beklenen)
    {
        Assert.Equal(beklenen, Normalizer.KullaniciAdi(girdi));
    }
}
