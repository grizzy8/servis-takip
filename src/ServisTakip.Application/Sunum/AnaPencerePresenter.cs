using ServisTakip.Application.Kimlik;

namespace ServisTakip.Application.Sunum;

/// <summary>Ana pencerenin mantığı: kullanıcıya göre menü kurar, yetkisiz sayfa açılmasını engeller (K4).</summary>
public sealed class AnaPencerePresenter
{
    public const string YetkisizSayfaMesaji = "Bu sayfaya erişim yetkiniz yok.";

    private readonly IAnaPencereGorunumu _gorunum;
    private readonly Oturum _oturum;
    private IReadOnlyList<MenuOgesi> _menu = [];

    public AnaPencerePresenter(IAnaPencereGorunumu gorunum, Oturum oturum)
    {
        _gorunum = gorunum ?? throw new ArgumentNullException(nameof(gorunum));
        _oturum = oturum ?? throw new ArgumentNullException(nameof(oturum));
    }

    public void Baslat()
    {
        _menu = AnaMenuKurali.Ogeler(_oturum.Rol);
        _gorunum.KullaniciBilgisiGoster(_oturum.AdSoyad, _oturum.Rol);
        _gorunum.MenuyuKur(_menu);
        if (_menu.Count > 0)
        {
            _gorunum.SayfaGoster(_menu[0]);
        }
    }

    public void MenuSecildi(string kod)
    {
        var oge = _menu.FirstOrDefault(o => o.Kod == kod);
        if (oge is null)
        {
            _gorunum.UyariGoster(YetkisizSayfaMesaji);
            return;
        }

        _gorunum.SayfaGoster(oge);
    }

    public void CikisIstendi() => _gorunum.OturumuKapat();
}
