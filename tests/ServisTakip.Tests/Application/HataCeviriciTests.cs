using ServisTakip.Application.Hatalar;
using ServisTakip.Domain;

namespace ServisTakip.Tests.Application;

/// <summary>G2: kullaniciya sade mesaj, ayrinti gunluge; ic ayrintilar (SQL, yol, parola) kullaniciya sizmaz.</summary>
public class HataCeviriciTests
{
    [Fact]
    public void Cevir_domainRuleViolation_showsItsOwnMessageAsWarning()
    {
        var sonuc = HataCevirici.Cevir(new DomainKuraliException("Teslim edilmiş iş emri değiştirilemez."));

        Assert.Equal("Teslim edilmiş iş emri değiştirilemez.", sonuc.KullaniciMesaji);
        Assert.Equal(GunlukDuzeyi.Uyari, sonuc.GunlukDuzeyi);
    }

    [Fact]
    public void Cevir_concurrencyConflict_showsFixedWarningAboutAnotherUser()
    {
        var sonuc = HataCevirici.Cevir(new EszamanliCakismaException());

        Assert.Contains("başka bir kullanıcı", sonuc.KullaniciMesaji);
        Assert.Equal(GunlukDuzeyi.Uyari, sonuc.GunlukDuzeyi);
    }

    [Theory]
    [InlineData("Npgsql: password authentication failed for user 'servis' Password=Gizli123")]
    [InlineData(@"SELECT * FROM ""IsEmri"" WHERE ... C:\Users\Lenovo\secret.txt")]
    public void Cevir_unknownException_hidesInternalDetailsAndLogsAsError(string icMesaj)
    {
        var sonuc = HataCevirici.Cevir(new InvalidOperationException(icMesaj));

        Assert.Equal(HataCevirici.BeklenmeyenHataMesaji, sonuc.KullaniciMesaji);
        Assert.DoesNotContain("Password", sonuc.KullaniciMesaji);
        Assert.DoesNotContain("SELECT", sonuc.KullaniciMesaji);
        Assert.DoesNotContain("C:\\", sonuc.KullaniciMesaji);
        Assert.Equal(GunlukDuzeyi.Hata, sonuc.GunlukDuzeyi);
    }

    [Fact]
    public void Cevir_unexpectedMessage_mentionsThatDetailsWereLogged()
    {
        Assert.Contains("günlüğe", HataCevirici.BeklenmeyenHataMesaji);
    }

    [Fact]
    public void Cevir_domainExceptionWrappedAsInner_isNotUnwrappedAndStaysGeneric()
    {
        // Kural hatasi yalnizca dogrudan ise mesaj gosterilir; sarili hatalar guvenli tarafta kalir.
        var sarili = new InvalidOperationException("dis", new DomainKuraliException("ic ayrinti"));

        var sonuc = HataCevirici.Cevir(sarili);

        Assert.Equal(HataCevirici.BeklenmeyenHataMesaji, sonuc.KullaniciMesaji);
    }

    [Fact]
    public void Cevir_null_throws()
    {
        Assert.Throws<ArgumentNullException>(() => HataCevirici.Cevir(null!));
    }

    [Theory]
    [InlineData("Failed to connect to 127.0.0.1:5432 Password=Gizli123")]
    [InlineData("57P03: the database system is starting up")]
    public void CevirBaslangic_dbOrUnknownFailure_showsConnectionMessageWithoutInternals(string icMesaj)
    {
        var sonuc = HataCevirici.CevirBaslangic(new InvalidOperationException(icMesaj));

        Assert.Equal(HataCevirici.VeritabaniBaglantiMesaji, sonuc.KullaniciMesaji);
        Assert.Contains("Veritabanına bağlanılamadı", sonuc.KullaniciMesaji);
        Assert.DoesNotContain("Password", sonuc.KullaniciMesaji);
        Assert.DoesNotContain("127.0.0.1", sonuc.KullaniciMesaji);
        Assert.Equal(GunlukDuzeyi.Hata, sonuc.GunlukDuzeyi);
    }

    [Fact]
    public void CevirBaslangic_domainRuleViolation_stillShowsItsOwnMessage()
    {
        var sonuc = HataCevirici.CevirBaslangic(new DomainKuraliException("Kategori adı boş olamaz."));

        Assert.Equal("Kategori adı boş olamaz.", sonuc.KullaniciMesaji);
        Assert.Equal(GunlukDuzeyi.Uyari, sonuc.GunlukDuzeyi);
    }
}
