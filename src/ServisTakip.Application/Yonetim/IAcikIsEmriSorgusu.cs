namespace ServisTakip.Application.Yonetim;

/// <summary>
/// Pasifleştirme/rol kurallarının "açık iş emri" sayımı (K3). Açık = Teslim Edildi dışındaki her durum (R2);
/// İptal ve Onarılamadı da cihaz teslim edilene kadar açıktır.
/// </summary>
public interface IAcikIsEmriSorgusu
{
    Task<int> TeknisyeninAsync(int kullaniciId, CancellationToken ct = default);

    Task<int> MusterininAsync(int musteriId, CancellationToken ct = default);

    Task<int> CihazinAsync(int cihazId, CancellationToken ct = default);
}
