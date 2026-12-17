namespace ServisTakip.Infrastructure.Ai;

/// <summary>
/// Gemini yapılandırması. Anahtar User Secrets'ta (<c>Ai:Gemini:ApiKey</c>) tutulur, repoya girmez. Anahtar boşsa AI kapalı kalır.
/// Varsayılan model, ücretsiz katmandaki kararlı hızlı modeldir; modeller değişebildiği için <c>Ai:Gemini:Model</c> ile değiştirilebilir.
/// </summary>
public sealed class GeminiSecenekleri
{
    public const string AnahtarYapilandirmaAdi = "Ai:Gemini:ApiKey";
    public const string ModelYapilandirmaAdi = "Ai:Gemini:Model";

    public string? ApiKey { get; init; }

    public string Model { get; init; } = "gemini-3.5-flash-lite";

    public string TemelAdres { get; init; } = "https://generativelanguage.googleapis.com";

    public int ZamanAsimiSaniye { get; init; } = 20;

    /// <summary>Geçici hata (429, 5xx) sonrası tek yeniden denemeden önce beklenen süre.</summary>
    public int YenidenDenemeBeklemeMs { get; init; } = 800;
}
