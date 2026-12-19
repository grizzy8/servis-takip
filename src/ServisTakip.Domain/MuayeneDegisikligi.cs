namespace ServisTakip.Domain;

/// <summary>
/// İptal ya da Onarılamadı'ya geçerken muayene ücretinin ve "alınır" bayrağının değiştirilmesi (docs/gereksinimler.md O2).
/// Yalnızca bu iki hedef durumla birlikte verilebilir.
/// </summary>
public sealed record MuayeneDegisikligi(decimal Ucret, bool Alinir);
