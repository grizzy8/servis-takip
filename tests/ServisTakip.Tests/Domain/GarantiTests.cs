using ServisTakip.Domain.Hesaplama;

namespace ServisTakip.Tests.Domain;

public class GarantiTests
{
    private static readonly DateTime Teslim = new(2026, 3, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Bitis_addsWarrantyDaysToDeliveryDate()
    {
        Assert.Equal(Teslim.AddDays(90), Garanti.Bitis(Teslim, 90));
    }

    [Fact]
    public void Bitis_zeroDays_isNullMeaningOutOfWarranty()
    {
        Assert.Null(Garanti.Bitis(Teslim, 0));
    }

    [Fact]
    public void Kapsamda_beforeEndAndExactlyAtEnd_isCovered_afterEnd_isNot()
    {
        var bitis = Teslim.AddDays(30);

        Assert.True(Garanti.Kapsamda(Teslim, 30, bitis.AddSeconds(-1)));
        Assert.True(Garanti.Kapsamda(Teslim, 30, bitis));
        Assert.False(Garanti.Kapsamda(Teslim, 30, bitis.AddSeconds(1)));
    }

    [Fact]
    public void Kapsamda_zeroDays_neverCovered()
    {
        Assert.False(Garanti.Kapsamda(Teslim, 0, Teslim));
    }
}
