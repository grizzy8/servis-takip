using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>Liste ekranının filtreleri. Tarihler Türkiye yerel günüdür (uçlar dahil) ve açılış tarihine uygulanır.</summary>
/// <param name="Durumlar">Boş ya da null ise durum filtresi yoktur.</param>
/// <param name="SadeceAtanmamis">Teknisyeni henüz atanmamış iş emirleri (Resepsiyon'un atama kuyruğu, I2).</param>
public sealed record IsEmriListeIstegi(
    IReadOnlyCollection<IsEmriDurumu>? Durumlar = null,
    int? TeknisyenId = null,
    bool SadeceAtanmamis = false,
    int? MusteriId = null,
    DateOnly? BaslangicTarihi = null,
    DateOnly? BitisTarihi = null,
    string? Arama = null,
    int Sayfa = 1,
    int SayfaBoyutu = IsEmriSorguServisi.VarsayilanSayfaBoyutu);
