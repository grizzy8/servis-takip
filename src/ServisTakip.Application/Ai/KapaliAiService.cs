namespace ServisTakip.Application.Ai;

/// <summary>Anahtar yokken kullanılan boş sağlayıcı: uygulama AI olmadan aynen çalışır (A5).</summary>
public sealed class KapaliAiService : IAiService
{
    public bool Etkin => false;

    public Task<string> JsonUretAsync(AiIstegi istek, CancellationToken ct = default) =>
        throw new AiHatasi("AI kapalı: sağlayıcı yapılandırılmamış.");
}
