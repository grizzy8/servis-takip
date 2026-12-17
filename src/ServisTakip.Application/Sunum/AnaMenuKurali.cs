using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Sunum;

/// <summary>
/// Hangi rol hangi ana sayfaları görür (K2, K4). Menüde olmayan sayfa açılamaz; asıl yetki denetimi her zaman servis
/// katmanındadır, menü yalnızca kullanıcıyı yanlış yere götürmemek içindir.
/// </summary>
public static class AnaMenuKurali
{
    public const string Musteriler = "musteriler";
    public const string IsEmirleri = "isemirleri";
    public const string Parcalar = "parcalar";
    public const string Hizmetler = "hizmetler";
    public const string Kullanicilar = "kullanicilar";
    public const string Raporlar = "raporlar";

    public static IReadOnlyList<MenuOgesi> Ogeler(Rol rol) => rol switch
    {
        Rol.Resepsiyon =>
        [
            new(Musteriler, "Müşteriler ve Cihazlar"),
            new(IsEmirleri, "İş Emirleri"),
        ],
        Rol.Teknisyen =>
        [
            new(IsEmirleri, "İş Emirlerim"),
        ],
        Rol.Yonetici =>
        [
            new(Musteriler, "Müşteriler ve Cihazlar"),
            new(IsEmirleri, "İş Emirleri"),
            new(Parcalar, "Parça ve Stok"),
            new(Hizmetler, "Hizmet Kalemleri"),
            new(Kullanicilar, "Kullanıcılar"),
            new(Raporlar, "Raporlar"),
        ],
        _ => [],
    };
}
