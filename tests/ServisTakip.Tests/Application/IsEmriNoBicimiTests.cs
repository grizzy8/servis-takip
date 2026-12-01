using ServisTakip.Application.IsEmirleri;

namespace ServisTakip.Tests.Application;

public class IsEmriNoBicimiTests
{
    [Theory]
    [InlineData("2026-06-15T09:00:00Z", 123, "2026-000123")]
    [InlineData("2026-12-31T20:59:59Z", 1, "2026-000001")]
    [InlineData("2026-12-31T21:00:00Z", 1, "2027-000001")]
    [InlineData("2026-06-15T09:00:00Z", 1234567, "2026-1234567")]
    public void Olustur_usesTurkeyYearAndSixDigitSequence(string utc, long sira, string beklenen)
    {
        var zaman = DateTime.SpecifyKind(DateTime.Parse(utc, null, System.Globalization.DateTimeStyles.AdjustToUniversal), DateTimeKind.Utc);

        Assert.Equal(beklenen, IsEmriNoBicimi.Olustur(zaman, sira));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Olustur_nonPositiveSequence_throws(long sira)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            IsEmriNoBicimi.Olustur(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), sira));
    }
}
