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

    private sealed class SahteDbHatasi(string sqlState, string mesaj = "Password=Gizli123 Host=127.0.0.1", Exception? ic = null)
        : System.Data.Common.DbException(mesaj, ic)
    {
        public override string? SqlState { get; } = sqlState;
    }

    public static TheoryData<Exception> BaglantiHatalari() => new()
    {
        new System.Net.Sockets.SocketException(10061),
        new TimeoutException("Password=Gizli123 zaman aşımı"),
        new IOException("bağlantı koptu Password=Gizli123"),
        new InvalidOperationException("sarmalanmış", new System.Net.Sockets.SocketException(10061)),
        new SahteDbHatasi("08006"),
        new SahteDbHatasi("28P01"),
        new SahteDbHatasi("57P03"),
        new InvalidOperationException("dış", new SahteDbHatasi(null!, "Exception while connecting", new System.Net.Sockets.SocketException())),
    };

    [Theory]
    [MemberData(nameof(BaglantiHatalari))]
    public void CevirBaslangic_connectionFailures_showConnectionMessageWithoutInternals(Exception hata)
    {
        var sonuc = HataCevirici.CevirBaslangic(hata);

        Assert.Equal(HataCevirici.VeritabaniBaglantiMesaji, sonuc.KullaniciMesaji);
        Assert.Contains("Veritabanına bağlanılamadı", sonuc.KullaniciMesaji);
        Assert.DoesNotContain("Password", sonuc.KullaniciMesaji);
        Assert.DoesNotContain("127.0.0.1", sonuc.KullaniciMesaji);
        Assert.Equal(GunlukDuzeyi.Hata, sonuc.GunlukDuzeyi);
    }

    [Theory]
    [InlineData("42P01")]
    [InlineData("42703")]
    public void CevirBaslangic_missingTableOrColumn_pointsToSchemaUpdateNotToDocker(string sqlState)
    {
        var sonuc = HataCevirici.CevirBaslangic(new SahteDbHatasi(sqlState, "relation \"Kullanicilar\" does not exist"));

        Assert.Equal(HataCevirici.VeritabaniSemaMesaji, sonuc.KullaniciMesaji);
        Assert.Contains("dotnet ef database update", sonuc.KullaniciMesaji);
        Assert.DoesNotContain("Docker", sonuc.KullaniciMesaji);
        Assert.DoesNotContain("Kullanicilar", sonuc.KullaniciMesaji);
        Assert.Equal(GunlukDuzeyi.Hata, sonuc.GunlukDuzeyi);
    }

    public static TheoryData<Exception> DigerHatalar() => new()
    {
        new InvalidOperationException("Failed to connect to 127.0.0.1:5432 Password=Gizli123"),
        new NullReferenceException(),
        new SahteDbHatasi("23505", "duplicate key Password=Gizli123"),
    };

    [Theory]
    [MemberData(nameof(DigerHatalar))]
    public void CevirBaslangic_otherFailures_showNeutralMessageThatDoesNotBlameTheDatabaseConnection(Exception hata)
    {
        var sonuc = HataCevirici.CevirBaslangic(hata);

        Assert.Equal(HataCevirici.BaslangicHatasiMesaji, sonuc.KullaniciMesaji);
        Assert.DoesNotContain("Docker", sonuc.KullaniciMesaji);
        Assert.DoesNotContain("Password", sonuc.KullaniciMesaji);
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
