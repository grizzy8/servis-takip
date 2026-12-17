using ServisTakip.Application.Kimlik;

namespace ServisTakip.Application.Sunum;

/// <summary>Giriş ekranının sunucuya (presenter) görünen yüzü. Ekran yalnızca gösterir ve değer okur; karar vermez.</summary>
public interface IGirisGorunumu
{
    string KullaniciAdi { get; }

    string Parola { get; }

    /// <summary>true iken giriş denemesi sürüyor: düğme ve alanlar kilitlenir, tekrar tıklama engellenir.</summary>
    bool Mesgul { set; }

    void HataGoster(string mesaj);

    void ParolayiTemizle();

    void GirisTamamlandi(Oturum oturum);
}
