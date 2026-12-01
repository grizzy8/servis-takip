using ServisTakip.Application.IsEmirleri;

namespace ServisTakip.Tests.Application;

public class IsEmriAramaSorgusuTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Olustur_blank_meansNoFilter(string? girdi)
    {
        Assert.Null(IsEmriAramaSorgusu.Olustur(girdi));
    }

    [Fact]
    public void Olustur_orderNumber_searchesNumberAndDigitsOnly()
    {
        var sorgu = IsEmriAramaSorgusu.Olustur(" 2026-000123 ")!;

        Assert.Equal("2026-000123", sorgu.IsEmriNo);
        Assert.Null(sorgu.AdNorm);
        Assert.Equal("2026000123", sorgu.Imei);
        Assert.Equal("2026-000123", sorgu.SeriNo);
    }

    [Fact]
    public void Olustur_name_usesTurkishInsensitiveFormAndSkipsImei()
    {
        var sorgu = IsEmriAramaSorgusu.Olustur("IŞIK Demir")!;

        Assert.Equal("isik demir", sorgu.AdNorm);
        Assert.Null(sorgu.Imei);
        Assert.Equal("IŞIK DEMIR", sorgu.SeriNo);
    }

    [Fact]
    public void Olustur_imeiWithSeparators_keepsOnlyDigits()
    {
        var sorgu = IsEmriAramaSorgusu.Olustur("35 123456 789012")!;

        Assert.Equal("35123456789012", sorgu.Imei);
        Assert.Null(sorgu.AdNorm);
    }

    [Fact]
    public void Olustur_serialNumber_isUpperCased()
    {
        var sorgu = IsEmriAramaSorgusu.Olustur("abc-123x")!;

        Assert.Equal("ABC-123X", sorgu.SeriNo);
        Assert.Equal("abc-123x", sorgu.AdNorm);
    }
}
