using System.Data.Common;
using System.Net.Sockets;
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

    public const string VeritabaniSemaMesaji =
        "Veritabanı şeması beklenen sürümde değil. 'dotnet ef database update' ile şemayı güncelleyip uygulamayı yeniden başlatın. Ayrıntılar günlüğe yazıldı.";

    public const string BaslangicHatasiMesaji =
        "Uygulama başlatılırken beklenmeyen bir hata oluştu. Ayrıntılar günlüğe yazıldı.";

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
    /// Uygulama açılışındaki (veritabanı hazırlığı/seed) hata. Bilinen kural hataları kendi mesajını gösterir. Gerisi
    /// türüne göre ayrılır, böylece kullanıcı yanlış yere bakmaz: bağlantı/kimlik hatası → "bağlanılamadı", eksik tablo
    /// ya da sütun → "şemayı güncelleyin", diğerleri → nötr başlangıç mesajı. Hiçbirinde iç ayrıntı gösterilmez.
    /// </summary>
    public static HataSonucu CevirBaslangic(Exception hata)
    {
        ArgumentNullException.ThrowIfNull(hata);

        if (hata is DomainKuraliException or EszamanliCakismaException)
        {
            return Cevir(hata);
        }

        var mesaj = BaslangicHatasiniSinifla(hata) switch
        {
            BaslangicHataTuru.Baglanti => VeritabaniBaglantiMesaji,
            BaslangicHataTuru.Sema => VeritabaniSemaMesaji,
            _ => BaslangicHatasiMesaji,
        };
        return new HataSonucu(mesaj, GunlukDuzeyi.Hata);
    }

    private enum BaslangicHataTuru
    {
        Diger,
        Baglanti,
        Sema,
    }

    /// <summary>İç içe hata zincirini dıştan içe gezer; ilk tanınan neden belirler (Npgsql bağlantı hatası, iç hata olarak SocketException taşır).</summary>
    private static BaslangicHataTuru BaslangicHatasiniSinifla(Exception hata)
    {
        for (var e = hata; e is not null; e = e.InnerException)
        {
            if (e is SocketException or TimeoutException or IOException)
            {
                return BaslangicHataTuru.Baglanti;
            }

            if (e is DbException { SqlState: { } durum })
            {
                // 08: bağlantı, 28: kimlik doğrulama, 57P: sunucu kapanıyor/açılıyor; 42P01/42703: tablo ya da sütun yok.
                if (durum.StartsWith("08", StringComparison.Ordinal)
                    || durum.StartsWith("28", StringComparison.Ordinal)
                    || durum.StartsWith("57P", StringComparison.Ordinal))
                {
                    return BaslangicHataTuru.Baglanti;
                }

                if (durum is "42P01" or "42703")
                {
                    return BaslangicHataTuru.Sema;
                }
            }
        }

        return BaslangicHataTuru.Diger;
    }
}
