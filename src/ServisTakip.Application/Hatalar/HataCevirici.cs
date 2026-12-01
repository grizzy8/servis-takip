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

    public const string VeritabaniBaglantiMesaji =
        "Veritabanına bağlanılamadı. PostgreSQL'in (Docker) çalıştığını ve bağlantı ayarını kontrol edip uygulamayı yeniden başlatın. Ayrıntılar günlüğe yazıldı.";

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

    /// <summary>
    /// Uygulama açılışındaki (veritabanı hazırlığı/seed) hata. Bilinen kural hataları kendi mesajını gösterir; geri kalan her şey
    /// bu aşamada pratikte veritabanına erişilememesidir, bu yüzden sabit bir bağlantı mesajı gösterilir (iç ayrıntı sızmaz).
    /// </summary>
    public static HataSonucu CevirBaslangic(Exception hata)
    {
        ArgumentNullException.ThrowIfNull(hata);

        return hata is DomainKuraliException or EszamanliCakismaException
            ? Cevir(hata)
            : new HataSonucu(VeritabaniBaglantiMesaji, GunlukDuzeyi.Hata);
    }
}
