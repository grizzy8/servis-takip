namespace ServisTakip.Application.IsEmirleri;

public interface IIsEmriSorguDeposu
{
    /// <summary>
    /// Sayfayı ve filtreye uyan toplam kayıt sayısını getirir; parça/hizmet/ödeme toplamları satırlarla birlikte,
    /// satır başına ek sorgu atılmadan (N+1 yok, R5) gelir. Sıra: açılış tarihi yeniden eskiye.
    /// </summary>
    Task<IsEmriHamSayfa> ListeleAsync(IsEmriListeSorgusu sorgu, CancellationToken ct = default);
}
