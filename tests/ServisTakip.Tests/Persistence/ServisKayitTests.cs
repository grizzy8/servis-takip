using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Ai;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Yonetim;
using ServisTakip.Infrastructure;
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

    [Fact]
    public void Services_areSingletons_soTheUiSharesOneInstance()
    {
        using var provider = ProviderKur();

        Assert.Same(provider.GetRequiredService<IsEmriIslemServisi>(), provider.GetRequiredService<IsEmriIslemServisi>());
    }
}
