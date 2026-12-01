using ServisTakip.Infrastructure.Kimlik;

namespace ServisTakip.Tests.Infrastructure;

public class BCryptParolaOzetleyiciTests
{
    // Dusuk maliyet testleri hizlandirir; varsayilan maliyet ayrica sinanir.
    private static BCryptParolaOzetleyici Hizli() => new(maliyet: 4);

    [Fact]
    public void Ozetle_neverContainsThePlainPassword()
    {
        var ozet = Hizli().Ozetle("GizliParola123");

        Assert.DoesNotContain("GizliParola123", ozet);
    }

    [Fact]
    public void Ozetle_samePasswordTwice_givesDifferentHashesBecauseOfSalt()
    {
        var ozetleyici = Hizli();

        Assert.NotEqual(ozetleyici.Ozetle("ayniParola"), ozetleyici.Ozetle("ayniParola"));
    }

    [Fact]
    public void Dogrula_correctAndWrongPassword()
    {
        var ozetleyici = Hizli();
        var ozet = ozetleyici.Ozetle("dogruParola");

        Assert.True(ozetleyici.Dogrula("dogruParola", ozet));
        Assert.False(ozetleyici.Dogrula("yanlisParola", ozet));
    }

    [Fact]
    public void Dogrula_unicodeAndVeryLongPasswords_work()
    {
        var ozetleyici = Hizli();
        var uzun = new string('ş', 200) + "ğ";

        var ozet = ozetleyici.Ozetle(uzun);

        Assert.True(ozetleyici.Dogrula(uzun, ozet));
        Assert.False(ozetleyici.Dogrula(new string('ş', 200) + "g", ozet));
    }

    [Theory]
    [InlineData("")]
    [InlineData("bu bir bcrypt ozeti degil")]
    public void Dogrula_malformedHash_returnsFalseInsteadOfThrowing(string bozukOzet)
    {
        Assert.False(Hizli().Dogrula("parola", bozukOzet));
    }

    [Fact]
    public void Ctor_defaultCost_isAtLeastTwelve()
    {
        var ozet = new BCryptParolaOzetleyici().Ozetle("parola1234");

        Assert.Contains("$12$", ozet);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(32)]
    public void Ctor_costOutsideBcryptRange_throws(int maliyet)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BCryptParolaOzetleyici(maliyet));
    }
}
