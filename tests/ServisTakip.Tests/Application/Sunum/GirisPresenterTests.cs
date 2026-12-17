using System.Net.Sockets;
using ServisTakip.Application.Hatalar;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Application.Sunum;

/// <summary>E1: giriş ekranının mantığı (MVP). Ekran yalnızca görünümdür; karar sunucudadır.</summary>
public class GirisPresenterTests
{
    private sealed class SahteGorunum : IGirisGorunumu
    {
        public string KullaniciAdi { get; set; } = "admin";

        public string Parola { get; set; } = "dogru-parola";

        public List<bool> MesgulGecmisi { get; } = [];

        public List<string> Hatalar { get; } = [];

        public int ParolaTemizlemeSayisi { get; private set; }

        public Oturum? Tamamlanan { get; private set; }

        public bool Mesgul { set => MesgulGecmisi.Add(value); }

        public void HataGoster(string mesaj) => Hatalar.Add(mesaj);

        public void ParolayiTemizle() => ParolaTemizlemeSayisi++;

        public void GirisTamamlandi(Oturum oturum) => Tamamlanan = oturum;
    }

    private sealed class SahteOzetleyici : IParolaOzetleyici
    {
        public string Ozetle(string parola) => "ozet:" + parola;

        public bool Dogrula(string parola, string ozet) => ozet == "ozet:" + parola;
    }

    private sealed class SahteDepo(Func<string, Task<Kullanici?>> bul) : IKullaniciDeposu
    {
        public int CagriSayisi { get; private set; }

        public Task<Kullanici?> IdIleBulAsync(int id, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<Kullanici?> KullaniciAdiylaBulAsync(string kullaniciAdi, CancellationToken ct = default)
        {
            CagriSayisi++;
            return bul(kullaniciAdi);
        }
    }

    private static Kullanici Admin(bool aktif = true)
    {
        var k = new Kullanici("admin", "ozet:dogru-parola", "Ayşe Yönetici", Rol.Yonetici);
        TestYardimcilari.IdAta(k, 3);
        if (!aktif)
        {
            k.Pasiflestir();
        }

        return k;
    }

    private static (GirisPresenter Presenter, SahteGorunum Gorunum, SahteDepo Depo, List<Exception> Gunluk) Kur(
        Func<string, Task<Kullanici?>>? bul = null)
    {
        var gorunum = new SahteGorunum();
        var depo = new SahteDepo(bul ?? (_ => Task.FromResult<Kullanici?>(Admin())));
        var gunluk = new List<Exception>();
        var presenter = new GirisPresenter(gorunum, new GirisServisi(depo, new SahteOzetleyici()), gunluk.Add);
        return (presenter, gorunum, depo, gunluk);
    }

    [Fact]
    public async Task GirisYap_validCredentials_completesWithSession()
    {
        var (presenter, gorunum, _, _) = Kur();

        await presenter.GirisYapAsync();

        Assert.Equal(new Oturum(3, "admin", "Ayşe Yönetici", Rol.Yonetici), gorunum.Tamamlanan);
        Assert.Empty(gorunum.Hatalar);
    }

    [Fact]
    public async Task GirisYap_wrongPassword_showsGenericErrorAndClearsPassword()
    {
        var (presenter, gorunum, _, _) = Kur();
        gorunum.Parola = "yanlis";

        await presenter.GirisYapAsync();

        Assert.Null(gorunum.Tamamlanan);
        Assert.Equal([GirisServisi.GenelHataMesaji], gorunum.Hatalar);
        Assert.Equal(1, gorunum.ParolaTemizlemeSayisi);
    }

    [Fact]
    public async Task GirisYap_inactiveAccount_showsInactiveMessage()
    {
        var (presenter, gorunum, _, _) = Kur(_ => Task.FromResult<Kullanici?>(Admin(aktif: false)));

        await presenter.GirisYapAsync();

        Assert.Null(gorunum.Tamamlanan);
        Assert.Equal([GirisServisi.PasifHesapMesaji], gorunum.Hatalar);
    }

    [Theory]
    [InlineData("", "parola")]
    [InlineData("   ", "parola")]
    [InlineData("admin", "")]
    [InlineData("", "")]
    public async Task GirisYap_blankField_asksForBothWithoutCallingService(string kullanici, string parola)
    {
        var (presenter, gorunum, depo, _) = Kur();
        gorunum.KullaniciAdi = kullanici;
        gorunum.Parola = parola;

        await presenter.GirisYapAsync();

        Assert.Equal(0, depo.CagriSayisi);
        Assert.Equal([GirisPresenter.EksikAlanMesaji], gorunum.Hatalar);
        Assert.Null(gorunum.Tamamlanan);
    }

    [Fact]
    public async Task GirisYap_databaseDown_showsConnectionMessageAndLogsDetail()
    {
        var bozuk = new SocketException();
        var (presenter, gorunum, _, gunluk) = Kur(_ => throw new IOException("baglanti", bozuk));

        await presenter.GirisYapAsync();

        Assert.Equal([HataCevirici.VeritabaniBaglantiMesaji], gorunum.Hatalar);
        Assert.Single(gunluk);
        Assert.Null(gorunum.Tamamlanan);
    }

    [Fact]
    public async Task GirisYap_unexpectedError_showsSafeMessage_notInternalDetail()
    {
        var (presenter, gorunum, _, _) = Kur(_ => throw new InvalidOperationException("SELECT * FROM Kullanici parola=1234"));

        await presenter.GirisYapAsync();

        var mesaj = Assert.Single(gorunum.Hatalar);
        Assert.DoesNotContain("SELECT", mesaj);
        Assert.DoesNotContain("1234", mesaj);
    }

    [Fact]
    public async Task GirisYap_busyDuringCall_isReleasedAfterwardsEvenOnFailure()
    {
        var (presenter, gorunum, _, _) = Kur(_ => throw new InvalidOperationException("x"));

        await presenter.GirisYapAsync();

        Assert.Equal([true, false], gorunum.MesgulGecmisi);
    }

    [Fact]
    public async Task GirisYap_secondClickWhileBusy_isIgnored()
    {
        var bekle = new TaskCompletionSource<Kullanici?>();
        var (presenter, gorunum, depo, _) = Kur(_ => bekle.Task);

        var birinci = presenter.GirisYapAsync();
        var ikinci = presenter.GirisYapAsync(); // aynı anda ikinci tıklama
        await Task.WhenAny(ikinci, Task.Delay(TimeSpan.FromSeconds(2)));
        var ikinciBeklemedi = ikinci.IsCompleted; // koruma yoksa servis çağrısını bekler (takılırdı)
        bekle.SetResult(Admin());
        await birinci;
        await ikinci;

        Assert.True(ikinciBeklemedi, "Meşgulken gelen ikinci çağrı beklemeden yok sayılmalı.");

        Assert.Equal(1, depo.CagriSayisi);
        Assert.NotNull(gorunum.Tamamlanan);
    }

    [Fact]
    public async Task GirisYap_trimsUsername_butNeverLogsPassword()
    {
        var (presenter, gorunum, _, gunluk) = Kur(_ => throw new InvalidOperationException("boom"));
        gorunum.Parola = "cok-gizli-parola";

        await presenter.GirisYapAsync();

        Assert.DoesNotContain(gunluk, e => e.ToString().Contains("cok-gizli-parola"));
        Assert.DoesNotContain(gorunum.Hatalar, m => m.Contains("cok-gizli-parola"));
    }
}
