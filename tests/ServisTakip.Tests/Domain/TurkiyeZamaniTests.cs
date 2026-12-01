using ServisTakip.Domain;

namespace ServisTakip.Tests.Domain;

public class TurkiyeZamaniTests
{
    [Theory]
    [InlineData("2026-12-31T20:59:59Z", 2026)]
    [InlineData("2026-12-31T21:00:00Z", 2027)]
    [InlineData("2027-01-01T00:00:00Z", 2027)]
    [InlineData("2026-06-15T12:00:00Z", 2026)]
    public void Yil_usesTurkeyLocalTime(string utc, int beklenen)
    {
        var zaman = DateTime.SpecifyKind(DateTime.Parse(utc, null, System.Globalization.DateTimeStyles.AdjustToUniversal), DateTimeKind.Utc);

        Assert.Equal(beklenen, TurkiyeZamani.Yil(zaman));
    }

    [Fact]
    public void Yil_nonUtcInput_throws()
    {
        Assert.Throws<DomainKuraliException>(() => TurkiyeZamani.Yil(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local)));
    }
}
