using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Sunum;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Enums;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application.Sunum;

/// <summary>Kullanıcı yönetimi sayfası (K3): ekleme, rol değiştirme, parola sıfırlama, pasifleştirme.</summary>
public class KullaniciSayfasiPresenterTests
{
    private static readonly Oturum Resepsiyon = new(3, "recep", "R", Rol.Resepsiyon);

    // Rol seçeneklerinin sırası: Resepsiyon, Teknisyen, Yönetici
    private const int ResepsiyonSirasi = 0;
    private const int TeknisyenSirasi = 1;
    private const int YoneticiSirasi = 2;

    private sealed class Ortam
    {
        public SahteKullaniciGorunumu Gorunum { get; } = new();
        public SahteKullaniciYonetimDeposu Depo { get; } = new();
        public SahteAcikIsEmriSorgusu Acik { get; } = new();
        public Oturum Yonetici { get; }
        public KullaniciSayfasiPresenter Presenter { get; }

        public Ortam(Oturum? oturum = null)
        {
            var admin = Depo.Tohumla("admin", Rol.Yonetici); // id 1
            Depo.Tohumla("ayse", Rol.Teknisyen); // id 2
            Depo.Tohumla("recep", Rol.Resepsiyon); // id 3
            Depo.Tohumla("eski", Rol.Teknisyen, aktif: false); // id 4
            Yonetici = new Oturum(admin.Id, "admin", "admin", Rol.Yonetici);
            var servis = new KullaniciYonetimServisi(Depo, Acik, new SahteOzetleyici());
            Presenter = new KullaniciSayfasiPresenter(Gorunum, servis, oturum ?? Yonetici);
        }
    }

    [Fact]
    public async Task Yukle_default_showsActiveUsersWithTurkishRoleNames()
    {
        var o = new Ortam();

        await o.Presenter.YukleAsync();

        Assert.Equal([("admin", "Yönetici"), ("ayse", "Teknisyen"), ("recep", "Resepsiyon")], o.Gorunum.Son.Select(k => (k.KullaniciAdi, k.Rol)));
        Assert.All(o.Gorunum.Son, k => Assert.True(k.Aktif));
    }

    [Fact]
    public async Task Yukle_showPassive_includesPassiveUsers()
    {
        var o = new Ortam();
        o.Gorunum.PasifleriGoster = true;

        await o.Presenter.YukleAsync();

        Assert.Equal(4, o.Gorunum.Son.Count);
        Assert.False(o.Gorunum.Son.Single(k => k.KullaniciAdi == "eski").Aktif);
    }

    [Fact]
    public async Task Yukle_nonManager_showsRoleMessage()
    {
        var o = new Ortam(Resepsiyon);

        await o.Presenter.YukleAsync();

        Assert.Empty(o.Gorunum.Gosterimler);
        Assert.Equal(["Kullanıcı yönetimi yalnızca Yönetici tarafından yapılır."], o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task Yeni_createsUserWithChosenRoleAndSelectsIt_passwordNeverShownBack()
    {
        var o = new Ortam();
        o.Gorunum.Girdiler.Enqueue(["Mehmet Usta", "mehmet", "uzun-parola-1", TeknisyenSirasi]);

        await o.Presenter.YeniKullaniciAsync();

        var yeni = (await o.Depo.ListAsync()).Single(k => k.KullaniciAdi == "mehmet");
        Assert.Equal(("Mehmet Usta", Rol.Teknisyen, "H:uzun-parola-1"), (yeni.AdSoyad, yeni.Rol, yeni.ParolaHash));
        Assert.Equal(yeni.Id, o.Gorunum.Gosterimler[^1].SeciliId);
        Assert.Equal(["admin", "ayse", "mehmet", "recep"], o.Gorunum.Son.Select(k => k.KullaniciAdi)); // kullanıcı adına göre sıralı
        var alanlar = o.Gorunum.GirdiIstekleri.Single().Alanlar;
        Assert.Equal(TeknisyenSirasi, alanlar.Single(a => a.Tur == AlanTuru.Secim).Baslangic); // varsayılan rol: Teknisyen
        Assert.Contains(alanlar, a => a.Tur == AlanTuru.Parola);
        Assert.Equal(["Resepsiyon", "Teknisyen", "Yönetici"], alanlar.Single(a => a.Tur == AlanTuru.Secim).Secenekler);
    }

    [Theory]
    [InlineData("Mehmet", "Mehmet!", "uzun-parola-1", "Kullanıcı adı yalnızca küçük harf (a-z), rakam, nokta ve alt çizgi içerebilir.")]
    [InlineData("Mehmet", "mehmet", "kisa", "Parola en az 8 karakter olmalıdır.")]
    [InlineData("Ayşe", "ayse", "uzun-parola-1", "Bu kullanıcı adı zaten kullanılıyor.")]
    public async Task Yeni_ruleViolations_showMessageAndCreateNothing(string ad, string kullaniciAdi, string parola, string mesaj)
    {
        var o = new Ortam();
        o.Gorunum.Girdiler.Enqueue([ad, kullaniciAdi, parola, TeknisyenSirasi]);

        await o.Presenter.YeniKullaniciAsync();

        Assert.Equal([mesaj], o.Gorunum.Hatalar);
        Assert.Equal(4, (await o.Depo.ListAsync()).Count);
    }

    [Fact]
    public async Task Yeni_cancelled_createsNothing()
    {
        var o = new Ortam();

        await o.Presenter.YeniKullaniciAsync();

        Assert.Equal(4, (await o.Depo.ListAsync()).Count);
        Assert.Empty(o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task RolDegistir_prefillsCurrentRole_andChangesIt()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        o.Gorunum.Girdiler.Enqueue([ResepsiyonSirasi]);

        await o.Presenter.RolDegistirAsync(3); // recep → Resepsiyon (aynı), sonra gerçek değişiklik
        o.Gorunum.Girdiler.Enqueue([YoneticiSirasi]);
        await o.Presenter.RolDegistirAsync(3);

        Assert.Equal(ResepsiyonSirasi, o.Gorunum.GirdiIstekleri[0].Alanlar.Single().Baslangic);
        Assert.Equal(Rol.Yonetici, (await o.Depo.GetByIdAsync(3))!.Rol);
        Assert.Equal(3, o.Gorunum.Gosterimler[^1].SeciliId);
    }

    [Fact]
    public async Task RolDegistir_preselectsCurrentRoleOfTheUser()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();

        await o.Presenter.RolDegistirAsync(2); // ayse: Teknisyen

        Assert.Equal(TeknisyenSirasi, o.Gorunum.GirdiIstekleri.Single().Alanlar.Single().Baslangic);
    }

    [Fact]
    public async Task RolDegistir_technicianWithOpenWorkOrders_isRefusedWithServiceMessage()
    {
        var o = new Ortam();
        o.Acik.Teknisyen[2] = 3;
        await o.Presenter.YukleAsync();
        o.Gorunum.Girdiler.Enqueue([ResepsiyonSirasi]);

        await o.Presenter.RolDegistirAsync(2);

        Assert.Single(o.Gorunum.Hatalar);
        Assert.Contains("3 açık iş emri", o.Gorunum.Hatalar[0]);
        Assert.Equal(Rol.Teknisyen, (await o.Depo.GetByIdAsync(2))!.Rol);
    }

    [Fact]
    public async Task ParolaSifirla_setsNewPasswordHash_shortPasswordRefused()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        o.Gorunum.Girdiler.Enqueue(["kisa"]);
        o.Gorunum.Girdiler.Enqueue(["yeni-uzun-parola"]);

        await o.Presenter.ParolaSifirlaAsync(2);
        Assert.Equal(["Parola en az 8 karakter olmalıdır."], o.Gorunum.Hatalar);
        Assert.Equal("H:x", (await o.Depo.GetByIdAsync(2))!.ParolaHash);

        await o.Presenter.ParolaSifirlaAsync(2);
        Assert.Equal("H:yeni-uzun-parola", (await o.Depo.GetByIdAsync(2))!.ParolaHash);
        Assert.Equal(AlanTuru.Parola, o.Gorunum.GirdiIstekleri[0].Alanlar.Single().Tur);
    }

    [Fact]
    public async Task DurumDegistir_activeUser_asksConfirmationThenDeactivates()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();

        await o.Presenter.DurumDegistirAsync(3);

        Assert.False((await o.Depo.GetByIdAsync(3))!.Aktif);
        Assert.Single(o.Gorunum.Onaylar);
        Assert.DoesNotContain(o.Gorunum.Son, k => k.Id == 3);
    }

    [Fact]
    public async Task DurumDegistir_declined_changesNothing()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        o.Gorunum.OnayCevabi = false;

        await o.Presenter.DurumDegistirAsync(3);

        Assert.True((await o.Depo.GetByIdAsync(3))!.Aktif);
    }

    [Fact]
    public async Task DurumDegistir_ownAccount_isRefusedWithServiceMessage()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();

        await o.Presenter.DurumDegistirAsync(1);

        Assert.Equal(["Yönetici kendi hesabını pasifleştiremez."], o.Gorunum.Hatalar);
        Assert.True((await o.Depo.GetByIdAsync(1))!.Aktif);
    }

    [Fact]
    public async Task DurumDegistir_passiveUser_activatesWithoutConfirmation()
    {
        var o = new Ortam();
        o.Gorunum.PasifleriGoster = true;
        await o.Presenter.YukleAsync();

        await o.Presenter.DurumDegistirAsync(4);

        Assert.True((await o.Depo.GetByIdAsync(4))!.Aktif);
        Assert.Empty(o.Gorunum.Onaylar);
    }

    [Fact]
    public async Task Command_whileAnotherIsRunning_isIgnored()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        Task? ikinci = null;
        o.Gorunum.GirdiSirasinda = () => ikinci ??= o.Presenter.YeniKullaniciAsync();

        await o.Presenter.YeniKullaniciAsync();
        await ikinci!;

        Assert.Single(o.Gorunum.GirdiIstekleri);
    }
}
