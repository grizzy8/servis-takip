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
        return garantiGun > 0 ? teslimTarihi.AddDays(garantiGun) : null;
    }

    public static bool Kapsamda(DateTime teslimTarihi, int garantiGun, DateTime simdi)
    {
        Guard.Utc(simdi, nameof(simdi));
        return Bitis(teslimTarihi, garantiGun) is { } bitis && simdi <= bitis;
    }
}
