using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>Depoya giden, normalize edilmiş sorgu: tarihler UTC aralığı, arama çözümlenmiş, sayfalama hesaplanmış.</summary>
public sealed record IsEmriListeSorgusu(
    IReadOnlyList<IsEmriDurumu>? Durumlar,
    int? TeknisyenId,
    bool SadeceAtanmamis,
    int? MusteriId,
    DateTime? AcilisBaslangicUtc,
    DateTime? AcilisBitisUtcHaric,
    IsEmriAramaSorgusu? Arama,
    int Atla,
    int Al);
