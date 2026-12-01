using ServisTakip.Application.Kimlik;

namespace ServisTakip.Tests.Application;

public class ParolaKuraliTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Dogrula_blank_returnsMessage(string? parola)
    {
        Assert.NotNull(ParolaKurali.Dogrula(parola));
    }

    [Theory]
    [InlineData("1234567")]
    [InlineData("kisa")]
    public void Dogrula_tooShort_returnsMessageMentioningMinimumLength(string parola)
    {
        var mesaj = ParolaKurali.Dogrula(parola);

        Assert.NotNull(mesaj);
        Assert.Contains(ParolaKurali.EnAzUzunluk.ToString(), mesaj);
    }

    [Theory]
    [InlineData("12345678")]
    [InlineData("Uzun bir parola cümlesi, boşluklu ve Türkçe karakterli: şğüöçı")]
    public void Dogrula_longEnough_returnsNull(string parola)
    {
        Assert.Null(ParolaKurali.Dogrula(parola));
    }
}
