using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ServisTakip.Application.Ai;

namespace ServisTakip.Infrastructure.Ai;

public static class GeminiKayit
{
    /// <summary>
    /// Anahtar verilmişse <see cref="IAiService"/> olarak Gemini kaydedilir; verilmemişse hiçbir şey değişmez ve AI kapalı kalır (A5).
    /// <see cref="ServiceCollectionExtensions.AddServisTakipServisleri"/> öncesinde ya da sonrasında çağrılabilir.
    /// Tek bir <see cref="HttpClient"/> paylaşılır; ek paket gerekmez.
    /// </summary>
    public static IServiceCollection AddGeminiAi(this IServiceCollection services, string? apiKey, string? model = null)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return services;
        }

        var varsayilan = new GeminiSecenekleri();
        var secenekler = new GeminiSecenekleri
        {
            ApiKey = apiKey,
            Model = string.IsNullOrWhiteSpace(model) ? varsayilan.Model : model.Trim(),
        };

        services.Replace(ServiceDescriptor.Singleton<IAiService>(_ =>
            new GeminiAiService(new HttpClient { Timeout = TimeSpan.FromSeconds(secenekler.ZamanAsimiSaniye) }, secenekler)));
        return services;
    }
}
