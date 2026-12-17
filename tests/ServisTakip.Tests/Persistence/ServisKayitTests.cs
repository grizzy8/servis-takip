using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Ai;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Yonetim;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Ai;
using ServisTakip.Infrastructure.Tohum;

namespace ServisTakip.Tests.Persistence;

/// <summary>
/// Uygulamanın servis kayıtları (composition root) arayüz açılmadan doğrulanır: yeni bir servis eklenip bağımlılığı
/// kaydedilmezse uygulama ancak ilk kullanımda patlardı. Bağlantı açılmaz (bağlam fabrikası tembeldir).
/// </summary>
public class ServisKayitTests
{
    private static ServiceProvider ProviderKur()
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddServisTakipVeriErisimi("Host=localhost;Database=kayit-testi;Username=x;Password=x")
            .AddServisTakipServisleri()
            .AddSingleton(new TohumSecenekleri(null, null));

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    [Fact]
    public void BuildingTheProvider_validatesEveryRegistrationAndItsDependencies()
    {
        using var provider = ProviderKur();

        Assert.NotNull(provider);
    }

    [Theory]
    [InlineData(typeof(GirisServisi))]
    [InlineData(typeof(IsEmriAcmaServisi))]
    [InlineData(typeof(IsEmriIslemServisi))]
    [InlineData(typeof(ParcaKullanimServisi))]
    [InlineData(typeof(HizmetKullanimServisi))]
    [InlineData(typeof(OdemeServisi))]
    [InlineData(typeof(IsEmriSorguServisi))]
    [InlineData(typeof(KullaniciYonetimServisi))]
    [InlineData(typeof(KayitDurumServisi))]
    [InlineData(typeof(KatalogServisi))]
    [InlineData(typeof(KalemSecenekleriServisi))]
    [InlineData(typeof(KategoriBilgiServisi))]
    [InlineData(typeof(VeriTohumlayici))]
    [InlineData(typeof(ArizaSiniflandirmaServisi))]
    [InlineData(typeof(AiOneriServisi))]
    public void EveryApplicationServiceTheUiNeeds_isResolvable(Type servisTuru)
    {
        using var provider = ProviderKur();

        Assert.NotNull(provider.GetRequiredService(servisTuru));
    }

    [Fact]
    public void AiService_defaultsToDisabledProvider_soAppRunsWithoutKey()
    {
        using var provider = ProviderKur();

        Assert.False(provider.GetRequiredService<IAiService>().Etkin);
    }

    [Theory]
    [InlineData(true)] // Gemini kaydı, servis kayıtlarından önce
    [InlineData(false)] // sonra
    public void AddGeminiAi_withKey_replacesDisabledProviderInEitherOrder(bool once)
    {
        var services = new ServiceCollection().AddLogging().AddServisTakipVeriErisimi("Host=localhost;Database=x;Username=x;Password=x");
        if (once)
        {
            services.AddGeminiAi("anahtar", "model-x");
            services.AddServisTakipServisleri();
        }
        else
        {
            services.AddServisTakipServisleri();
            services.AddGeminiAi("anahtar", "model-x");
        }

        using var provider = services.AddSingleton(new TohumSecenekleri(null, null))
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
        var ai = provider.GetRequiredService<IAiService>();

        Assert.IsType<GeminiAiService>(ai);
        Assert.True(ai.Etkin);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void AddGeminiAi_withoutKey_keepsAiDisabled(string? anahtar)
    {
        var services = new ServiceCollection().AddLogging().AddServisTakipVeriErisimi("Host=localhost;Database=x;Username=x;Password=x")
            .AddServisTakipServisleri().AddGeminiAi(anahtar);

        using var provider = services.AddSingleton(new TohumSecenekleri(null, null)).BuildServiceProvider();

        Assert.IsType<KapaliAiService>(provider.GetRequiredService<IAiService>());
    }

    [Fact]
    public void Services_areSingletons_soTheUiSharesOneInstance()
    {
        using var provider = ProviderKur();

        Assert.Same(provider.GetRequiredService<IsEmriIslemServisi>(), provider.GetRequiredService<IsEmriIslemServisi>());
    }
}
