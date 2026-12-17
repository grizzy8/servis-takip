using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Tests.Application.Sunum;

/// <summary>E1: ana pencerenin rol bazlı menüsü (K2, K4) ve oturum akışı.</summary>
public class AnaPencerePresenterTests
{
    private sealed class SahteGorunum : IAnaPencereGorunumu
    {
        public string? Baslik { get; private set; }

        public IReadOnlyList<MenuOgesi> Menu { get; private set; } = [];

        public List<string> AcilanSayfalar { get; } = [];

        public List<string> Uyarilar { get; } = [];

        public int KapatmaSayisi { get; private set; }

        public void KullaniciBilgisiGoster(string adSoyad, Rol rol) => Baslik = $"{adSoyad} ({rol})";

        public void MenuyuKur(IReadOnlyList<MenuOgesi> ogeler) => Menu = ogeler;

        public void SayfaGoster(MenuOgesi oge) => AcilanSayfalar.Add(oge.Kod);

        public void UyariGoster(string mesaj) => Uyarilar.Add(mesaj);

        public void OturumuKapat() => KapatmaSayisi++;
    }

    private static Oturum Kisi(Rol rol) => new(1, "kisi", "Ali Veli", rol);

    private static (AnaPencerePresenter Presenter, SahteGorunum Gorunum) Kur(Rol rol)
    {
        var gorunum = new SahteGorunum();
        return (new AnaPencerePresenter(gorunum, Kisi(rol)), gorunum);
    }

    [Theory]
    [InlineData(Rol.Resepsiyon, new[] { "musteriler", "isemirleri" })]
    [InlineData(Rol.Teknisyen, new[] { "isemirleri" })]
    [InlineData(Rol.Yonetici, new[] { "musteriler", "isemirleri", "parcalar", "hizmetler", "kullanicilar", "raporlar" })]
    public void Menu_isRoleSpecific(Rol rol, string[] beklenenKodlar)
    {
        var kodlar = AnaMenuKurali.Ogeler(rol).Select(o => o.Kod).ToArray();

        Assert.Equal(beklenenKodlar, kodlar);
    }

    [Fact]
    public void Menu_everyItemHasTurkishTitle()
    {
        foreach (var rol in Enum.GetValues<Rol>())
        {
            Assert.All(AnaMenuKurali.Ogeler(rol), o => Assert.False(string.IsNullOrWhiteSpace(o.Baslik)));
        }
    }

    [Fact]
    public void Baslat_showsUserBuildsMenuAndOpensFirstPage()
    {
        var (presenter, gorunum) = Kur(Rol.Resepsiyon);

        presenter.Baslat();

        Assert.Equal("Ali Veli (Resepsiyon)", gorunum.Baslik);
        Assert.Equal(["musteriler", "isemirleri"], gorunum.Menu.Select(o => o.Kod));
        Assert.Equal(["musteriler"], gorunum.AcilanSayfalar);
    }

    [Fact]
    public void MenuSecildi_allowedItem_opensPage()
    {
        var (presenter, gorunum) = Kur(Rol.Yonetici);
        presenter.Baslat();

        presenter.MenuSecildi("kullanicilar");

        Assert.Equal("kullanicilar", gorunum.AcilanSayfalar[^1]);
        Assert.Empty(gorunum.Uyarilar);
    }

    [Theory]
    [InlineData(Rol.Resepsiyon, "kullanicilar")]
    [InlineData(Rol.Resepsiyon, "parcalar")]
    [InlineData(Rol.Teknisyen, "musteriler")]
    [InlineData(Rol.Teknisyen, "hizmetler")]
    [InlineData(Rol.Resepsiyon, "yok-boyle-bir-sayfa")]
    public void MenuSecildi_notAllowedForRole_isBlockedWithMessage(Rol rol, string kod)
    {
        var (presenter, gorunum) = Kur(rol);
        presenter.Baslat();
        var onceki = gorunum.AcilanSayfalar.Count;

        presenter.MenuSecildi(kod);

        Assert.Equal(onceki, gorunum.AcilanSayfalar.Count);
        Assert.Equal([AnaPencerePresenter.YetkisizSayfaMesaji], gorunum.Uyarilar);
    }

    [Fact]
    public void CikisIstendi_closesSession()
    {
        var (presenter, gorunum) = Kur(Rol.Teknisyen);

        presenter.CikisIstendi();

        Assert.Equal(1, gorunum.KapatmaSayisi);
    }

    [Fact]
    public void Constructor_rejectsNulls()
    {
        Assert.Throws<ArgumentNullException>(() => new AnaPencerePresenter(null!, Kisi(Rol.Yonetici)));
        Assert.Throws<ArgumentNullException>(() => new AnaPencerePresenter(new SahteGorunum(), null!));
    }
}
