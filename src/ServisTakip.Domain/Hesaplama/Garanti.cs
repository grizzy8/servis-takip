namespace ServisTakip.Domain.Hesaplama;

/// <summary>
/// Garanti bitişi (GR1): teslim tarihi + garanti süresi (gün). Süre 0 ise garanti dışıdır.
/// Bitiş anının kendisi hâlâ kapsam içi sayılır (varsayım; 04'te sınır belirtilmemiş).
/// </summary>
public static class Garanti
{
    public static DateTime? Bitis(DateTime teslimTarihi, int garantiGun)
    {
        Guard.Utc(teslimTarihi, nameof(teslimTarihi));
        if (garantiGun <= 0)
        {
            return null;
        }

        // Sınır katalogda zaten uygulanır; yine de eski/bozuk kayıt tarih taşmasıyla (ArgumentOutOfRangeException)
        // patlamasın, anlaşılır bir kural hatası olsun.
        Guard.GarantiGun(garantiGun, "Garanti süresi");
        return teslimTarihi.AddDays(garantiGun);
    }

    public static bool Kapsamda(DateTime teslimTarihi, int garantiGun, DateTime simdi)
    {
        Guard.Utc(simdi, nameof(simdi));
        return Bitis(teslimTarihi, garantiGun) is { } bitis && simdi <= bitis;
    }
}
