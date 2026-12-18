using Npgsql;

namespace ServisTakip.Infrastructure;

/// <summary>
/// Bulut sağlayıcılar (Neon vb.) bağlantıyı <c>postgresql://kullanici:parola@sunucu/veritabani?sslmode=require</c> adresi
/// olarak verir; Npgsql bu biçimi doğrudan okumaz. Bu sınıf adresi Npgsql'in anahtar=değer biçimine çevirir. Zaten
/// anahtar=değer biçimindeki dizeler olduğu gibi geçer. Parola hiçbir yere yazılmaz ya da günlüğe girmez.
/// </summary>
public static class BaglantiDizesiCozucu
{
    private static readonly string[] AdresOnekleri = ["postgresql://", "postgres://"];

    /// <summary>Uzak (yerel olmayan) sunucuda boşta kalan bağlantı bu süreden sonra havuzdan atılır: sağlayıcı boşta
    /// kalan sunucuyu uyutunca ölü bağlantı kullanılmasın diye (Neon 5 dk sonra uyutur).</summary>
    public const int UzakBosBaglantiOmruSaniye = 30;

    public static string Coz(string baglanti)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baglanti);
        var kirpilmis = baglanti.Trim();
        if (!AdresOnekleri.Any(o => kirpilmis.StartsWith(o, StringComparison.OrdinalIgnoreCase)))
        {
            return kirpilmis;
        }

        if (!Uri.TryCreate(kirpilmis, UriKind.Absolute, out var adres) || string.IsNullOrEmpty(adres.Host))
        {
            throw new InvalidOperationException("Veritabanı bağlantı adresi çözümlenemedi. 'postgresql://kullanici:parola@sunucu/veritabani' biçiminde olmalıdır.");
        }

        var kullanici = adres.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = adres.Host,
            Port = adres.Port > 0 ? adres.Port : 5432,
            Database = Uri.UnescapeDataString(adres.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(kullanici[0]),
        };

        if (kullanici.Length > 1)
        {
            builder.Password = Uri.UnescapeDataString(kullanici[1]);
        }

        foreach (var parca in adres.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = parca.Split('=', 2);
            var deger = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : "";
            switch (kv[0].ToLowerInvariant())
            {
                case "sslmode":
                    builder.SslMode = SslModuCoz(deger);
                    break;
                case "channel_binding":
                    builder.ChannelBinding = KanalBaglamayiCoz(deger);
                    break;
                case "application_name":
                    builder.ApplicationName = deger;
                    break;
                default:
                    break; // bilinmeyen sorgu parametreleri yok sayılır (örn. options)
            }
        }

        if (!YerelMi(builder.Host!))
        {
            builder.ConnectionIdleLifetime = UzakBosBaglantiOmruSaniye;
            builder.Timeout = 30; // uyuyan sunucunun uyanması birkaç saniye sürebilir
        }

        return builder.ConnectionString;
    }

    private static SslMode SslModuCoz(string deger) => deger.ToLowerInvariant() switch
    {
        "disable" => SslMode.Disable,
        "allow" => SslMode.Allow,
        "prefer" => SslMode.Prefer,
        "require" => SslMode.Require,
        "verify-ca" => SslMode.VerifyCA,
        "verify-full" => SslMode.VerifyFull,
        _ => throw new InvalidOperationException($"Bilinmeyen sslmode değeri: '{deger}'."),
    };

    private static ChannelBinding KanalBaglamayiCoz(string deger) => deger.ToLowerInvariant() switch
    {
        "disable" => ChannelBinding.Disable,
        "prefer" => ChannelBinding.Prefer,
        "require" => ChannelBinding.Require,
        _ => throw new InvalidOperationException($"Bilinmeyen channel_binding değeri: '{deger}'."),
    };

    private static bool YerelMi(string sunucu) =>
        sunucu.Equals("localhost", StringComparison.OrdinalIgnoreCase) || sunucu is "127.0.0.1" or "::1";
}
