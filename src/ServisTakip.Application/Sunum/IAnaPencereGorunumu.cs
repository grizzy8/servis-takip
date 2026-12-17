using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Sunum;

public interface IAnaPencereGorunumu
{
    void KullaniciBilgisiGoster(string adSoyad, Rol rol);

    void MenuyuKur(IReadOnlyList<MenuOgesi> ogeler);

    void SayfaGoster(MenuOgesi oge);

    void UyariGoster(string mesaj);

    /// <summary>Oturumu kapatır ve giriş ekranına döner.</summary>
    void OturumuKapat();
}
