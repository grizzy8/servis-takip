using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

public class StokHareketiTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void IsEmriKullanim_storesNegativeAmountAndOrderId()
    {
        var hareket = StokHareketi.IsEmriKullanim(parcaId: 4, adet: 2, isEmriId: 9, kullaniciId: 1, Simdi);

        Assert.Equal(StokHareketTuru.IsEmriKullanim, hareket.Tur);
        Assert.Equal(-2, hareket.Miktar);
        Assert.Equal(9, hareket.IsEmriId);
        Assert.Equal(4, hareket.ParcaId);
    }

    [Fact]
    public void IsEmriGeriAlma_storesPositiveAmountAndOrderId()
    {
        var hareket = StokHareketi.IsEmriGeriAlma(4, 2, 9, 1, Simdi);

        Assert.Equal(StokHareketTuru.IsEmriGeriAlma, hareket.Tur);
        Assert.Equal(2, hareket.Miktar);
        Assert.Equal(9, hareket.IsEmriId);
    }

    [Fact]
    public void Giris_hasNoOrderId()
    {
        var hareket = StokHareketi.Giris(4, 5, 1, Simdi);

        Assert.Equal(5, hareket.Miktar);
        Assert.Null(hareket.IsEmriId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void OrderMovements_nonPositiveQuantity_throw(int adet)
    {
        Assert.Throws<DomainKuraliException>(() => StokHareketi.IsEmriKullanim(4, adet, 9, 1, Simdi));
        Assert.Throws<DomainKuraliException>(() => StokHareketi.IsEmriGeriAlma(4, adet, 9, 1, Simdi));
        Assert.Throws<DomainKuraliException>(() => StokHareketi.Giris(4, adet, 1, Simdi));
    }

    [Fact]
    public void Duzeltme_zero_throws_andNonZeroIsKeptWithSign()
    {
        Assert.Throws<DomainKuraliException>(() => StokHareketi.Duzeltme(4, 0, 1, Simdi));

        Assert.Equal(-3, StokHareketi.Duzeltme(4, -3, 1, Simdi).Miktar);
        Assert.Equal(3, StokHareketi.Duzeltme(4, 3, 1, Simdi).Miktar);
    }

    [Fact]
    public void Factories_nonUtcDate_throw()
    {
        Assert.Throws<DomainKuraliException>(() => StokHareketi.Giris(4, 1, 1, DateTime.Now));
    }
}
