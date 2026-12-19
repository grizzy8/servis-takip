using ServisTakip.Application.Kimlik;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Application;

/// <summary>docs/gereksinimler.md K1/K4: giris; kullanici adi sizdirilmaz, parola duz saklanmaz.</summary>
public class GirisServisiTests
{
    private sealed class SahteOzetleyici : IParolaOzetleyici
    {
        public int DogrulaCagriSayisi { get; private set; }

        public string Ozetle(string parola) => "H:" + parola;

        public bool Dogrula(string parola, string ozet)
        {
            DogrulaCagriSayisi++;
            return ozet == "H:" + parola;
        }
    }

    private sealed class SahteDepo(params Kullanici[] kullanicilar) : IKullaniciDeposu
    {
        public string? SonSorgulanan { get; private set; }

        public Task<Kullanici?> IdIleBulAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(kullanicilar.FirstOrDefault(k => k.Id == id));

        public Task<Kullanici?> KullaniciAdiylaBulAsync(string kullaniciAdi, CancellationToken ct = default)
        {
            SonSorgulanan = kullaniciAdi;
            return Task.FromResult(kullanicilar.FirstOrDefault(k => k.KullaniciAdi == kullaniciAdi));
        }
    }

    private static Kullanici Ali(bool aktif = true)
    {
        var kullanici = new Kullanici("ali", "H:dogruParola", "Ali Veli", Rol.Teknisyen);
        if (!aktif)
        {
            kullanici.Pasiflestir();
        }
        return kullanici;
    }

    private static (GirisServisi Servis, SahteOzetleyici Ozetleyici, SahteDepo Depo) Kur(params Kullanici[] kullanicilar)
    {
        var ozetleyici = new SahteOzetleyici();
        var depo = new SahteDepo(kullanicilar);
        return (new GirisServisi(depo, ozetleyici), ozetleyici, depo);
    }

    [Fact]
    public async Task GirisYap_correctCredentials_returnsSessionWithoutHash()
    {
        var (servis, _, _) = Kur(Ali());

        var sonuc = await servis.GirisYapAsync("ali", "dogruParola");

        Assert.True(sonuc.Basarili);
        Assert.Null(sonuc.Mesaj);
        Assert.Equal("ali", sonuc.Oturum!.KullaniciAdi);
        Assert.Equal("Ali Veli", sonuc.Oturum.AdSoyad);
        Assert.Equal(Rol.Teknisyen, sonuc.Oturum.Rol);
        Assert.DoesNotContain("H:", sonuc.Oturum.ToString());
    }

    [Fact]
    public async Task GirisYap_userNameIsNormalizedBeforeLookup()
    {
        var (servis, _, depo) = Kur(Ali());

        var sonuc = await servis.GirisYapAsync("  ALI ", "dogruParola");

        Assert.True(sonuc.Basarili);
        Assert.Equal("ali", depo.SonSorgulanan);
    }

    [Fact]
    public async Task GirisYap_wrongPassword_returnsGenericMessage()
    {
        var (servis, _, _) = Kur(Ali());

        var sonuc = await servis.GirisYapAsync("ali", "yanlis");

        Assert.False(sonuc.Basarili);
        Assert.Null(sonuc.Oturum);
        Assert.Equal(GirisServisi.GenelHataMesaji, sonuc.Mesaj);
    }

    [Fact]
    public async Task GirisYap_unknownUser_returnsSameGenericMessageAsWrongPassword()
    {
        var (servis, _, _) = Kur(Ali());

        var yanlisParola = await servis.GirisYapAsync("ali", "yanlis");
        var bilinmeyen = await servis.GirisYapAsync("yok", "yanlis");

        Assert.Equal(yanlisParola.Mesaj, bilinmeyen.Mesaj);
        Assert.False(bilinmeyen.Basarili);
    }

    [Fact]
    public async Task GirisYap_unknownUser_stillRunsAVerificationToEqualizeTiming()
    {
        var (servis, ozetleyici, _) = Kur(Ali());

        await servis.GirisYapAsync("yok", "herhangi");

        Assert.True(ozetleyici.DogrulaCagriSayisi >= 1);
    }

    [Fact]
    public async Task GirisYap_inactiveUserWithCorrectPassword_saysAccountIsPassive()
    {
        var (servis, _, _) = Kur(Ali(aktif: false));

        var sonuc = await servis.GirisYapAsync("ali", "dogruParola");

        Assert.False(sonuc.Basarili);
        Assert.Equal(GirisServisi.PasifHesapMesaji, sonuc.Mesaj);
    }

    [Fact]
    public async Task GirisYap_inactiveUserWithWrongPassword_doesNotRevealPassiveState()
    {
        var (servis, _, _) = Kur(Ali(aktif: false));

        var sonuc = await servis.GirisYapAsync("ali", "yanlis");

        Assert.Equal(GirisServisi.GenelHataMesaji, sonuc.Mesaj);
    }

    [Theory]
    [InlineData(null, "parola")]
    [InlineData("", "parola")]
    [InlineData("   ", "parola")]
    [InlineData("ali", null)]
    [InlineData("ali", "")]
    public async Task GirisYap_blankInput_failsGenericallyWithoutQueryingTheStore(string? ad, string? parola)
    {
        var (servis, _, depo) = Kur(Ali());

        var sonuc = await servis.GirisYapAsync(ad, parola);

        Assert.False(sonuc.Basarili);
        Assert.Equal(GirisServisi.GenelHataMesaji, sonuc.Mesaj);
        Assert.Null(depo.SonSorgulanan);
    }
}
