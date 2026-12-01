using ServisTakip.Domain;

namespace ServisTakip.Application.Hatalar;

/// <summary>
/// Bir hatayı kullanıcıya gösterilecek sade mesaja ve günlük önemine çevirir (G1, G2).
/// Yalnızca bilinen, açıklanabilir hataların mesajı gösterilir; diğer her şey için sabit bir mesaj
/// kullanılır, böylece SQL metni, dosya yolu ya da parola gibi iç ayrıntılar kullanıcıya sızmaz.
/// </summary>
public static class HataCevirici
{
    public const string BeklenmeyenHataMesaji = "Beklenmeyen bir hata oluştu. Ayrıntılar günlüğe yazıldı.";

    private const string CakismaMesaji =
        "Bu kayıt başka bir kullanıcı tarafından değiştirildi. Lütfen kaydı yenileyip işlemi tekrar deneyin.";

    public static HataSonucu Cevir(Exception hata)
    {
        ArgumentNullException.ThrowIfNull(hata);

        return hata switch
        {
            DomainKuraliException kural => new HataSonucu(kural.Message, GunlukDuzeyi.Uyari),
            EszamanliCakismaException => new HataSonucu(CakismaMesaji, GunlukDuzeyi.Uyari),
            _ => new HataSonucu(BeklenmeyenHataMesaji, GunlukDuzeyi.Hata),
        };
    }
}
