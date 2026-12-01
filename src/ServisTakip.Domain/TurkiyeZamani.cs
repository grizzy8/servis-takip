namespace ServisTakip.Domain;

/// <summary>
/// UTC saklanan zamanın Türkiye saatindeki karşılığı (CLAUDE.md: ay/yıl hesapları Türkiye saatine göre).
/// Saat dilimi sabit bir sapma olarak yazılmaz, işletim sisteminin saat dilimi verisinden okunur.
/// </summary>
public static class TurkiyeZamani
{
    private static readonly Lazy<TimeZoneInfo> Dilim = new(DilimiBul);

    public static DateTime Yerel(DateTime utc)
    {
        Guard.Utc(utc, nameof(utc));
        return TimeZoneInfo.ConvertTimeFromUtc(utc, Dilim.Value);
    }

    public static int Yil(DateTime utc) => Yerel(utc).Year;

    /// <summary>Türkiye yerel gününün başlangıcı (00:00) UTC olarak; tarih aralığı filtrelerinde kullanılır.</summary>
    public static DateTime GunBaslangiciUtc(DateOnly gun) =>
        TimeZoneInfo.ConvertTimeToUtc(gun.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), Dilim.Value);

    private static TimeZoneInfo DilimiBul()
    {
        // Windows "Turkey Standard Time", Linux/macOS "Europe/Istanbul" adını kullanır.
        foreach (var kimlik in new[] { "Turkey Standard Time", "Europe/Istanbul" })
        {
            if (TimeZoneInfo.TryFindSystemTimeZoneById(kimlik, out var dilim))
            {
                return dilim;
            }
        }

        throw new InvalidOperationException("Türkiye saat dilimi bu sistemde bulunamadı.");
    }
}
