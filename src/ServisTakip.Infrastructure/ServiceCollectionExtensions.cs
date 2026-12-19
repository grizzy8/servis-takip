using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ServisTakip.Application.Ai;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.Depolar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Raporlar;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Cihazlar;
using ServisTakip.Infrastructure.Depolar;
using ServisTakip.Infrastructure.IsEmirleri;
using ServisTakip.Infrastructure.Kimlik;
using ServisTakip.Infrastructure.Musteriler;
using ServisTakip.Infrastructure.Persistence;
using ServisTakip.Infrastructure.Raporlar;
using ServisTakip.Infrastructure.Tohum;
using ServisTakip.Infrastructure.Yonetim;

namespace ServisTakip.Infrastructure;

public static class ServiceCollectionExtensions
{
    /// <summary>Yapılandırmadaki bağlantı dizesinin anahtarı (User Secrets ya da ortam değişkeni ile verilir).</summary>
    public const string BaglantiAnahtari = "ConnectionStrings:ServisTakip";

    /// <summary>
    /// Veri erişimini kaydeder. <see cref="ServisTakipDbContext"/> doğrudan değil, işlem başına kısa ömürlü
    /// bağlam üreten <see cref="IDbContextFactory{TContext}"/> ile kullanılır (docs/gereksinimler.md B6). Bağlantı dizesi
    /// eksikse uygulama açılışta anlaşılır bir hatayla durur; sır kaynak koda yazılmaz (G8).
    /// </summary>
    public static IServiceCollection AddServisTakipVeriErisimi(this IServiceCollection services, string? baglantiDizesi)
    {
        if (string.IsNullOrWhiteSpace(baglantiDizesi))
        {
            throw new InvalidOperationException(
                $"Veritabanı bağlantı dizesi bulunamadı. '{BaglantiAnahtari}' User Secrets, "
                + "ortam değişkeni (ConnectionStrings__ServisTakip) ya da exe'nin yanındaki appsettings.local.json dosyasıyla verilmelidir.");
        }

        var cozulmus = BaglantiDizesiCozucu.Coz(baglantiDizesi);
        services.AddDbContextFactory<ServisTakipDbContext>(secenekler => secenekler.UseNpgsql(cozulmus));
        return services;
    }

    /// <summary>
    /// Uygulama servisleri ve veri erişim uygulamaları (tek örnek: bağlam işlem başına fabrikadan üretilir, servisler durumsuzdur).
    /// Arayüz ve testler aynı kayıt listesini kullanır; kayıt eksikse test kırılır. <see cref="TohumSecenekleri"/> yapılandırmaya
    /// bağlı olduğu için çağıran kaydeder; <see cref="TimeProvider"/> burada <see cref="TimeProvider.System"/> olarak eklenir.
    /// </summary>
    public static IServiceCollection AddServisTakipServisleri(this IServiceCollection services)
    {
        services.AddSingleton<IParolaOzetleyici, BCryptParolaOzetleyici>();
        services.AddSingleton<IKullaniciDeposu, EfKullaniciDeposu>();
        services.AddSingleton<GirisServisi>();
        services.AddSingleton<IMusteriDeposu, EfMusteriDeposu>();
        services.AddSingleton<MusteriServisi>();
        services.AddSingleton<ICihazDeposu, EfCihazDeposu>();
        services.AddSingleton<CihazServisi>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IIsEmriDeposu, EfIsEmriDeposu>();
        services.AddSingleton<IsEmriAcmaServisi>();
        services.AddSingleton<IKilitliIsEmriCalistirici, EfKilitliIsEmriCalistirici>();
        services.AddSingleton<IsEmriIslemServisi>();
        services.AddSingleton<ParcaKullanimServisi>();
        services.AddSingleton<HizmetKullanimServisi>();
        services.AddSingleton<OdemeServisi>();
        services.AddSingleton<IIsEmriSorguDeposu, EfIsEmriSorguDeposu>();
        services.AddSingleton<IsEmriSorguServisi>();
        services.AddSingleton<IRaporDeposu, EfRaporDeposu>();
        services.AddSingleton<RaporServisi>();
        services.AddSingleton<IAcikIsEmriSorgusu, EfAcikIsEmriSorgusu>();
        services.AddSingleton<IKullaniciYonetimDeposu, EfKullaniciYonetimDeposu>();
        services.AddSingleton<IParcaDeposu, EfParcaDeposu>();
        services.AddSingleton<IRepository<HizmetKalemi>, EfRepository<HizmetKalemi>>();
        services.AddSingleton<KullaniciYonetimServisi>();
        services.AddSingleton<KayitDurumServisi>();
        services.AddSingleton<KatalogServisi>();
        services.AddSingleton<KalemSecenekleriServisi>();
        services.AddSingleton<VeriTohumlayici>();

        // AI: varsayılan sağlayıcı kapalıdır (A5); gerçek sağlayıcı kaydı bunu değiştirir (Replace).
        services.TryAddSingleton<IAiService, KapaliAiService>();
        services.AddSingleton<IRepository<ArizaKategorisi>, EfRepository<ArizaKategorisi>>();
        services.AddSingleton<ArizaSiniflandirmaServisi>();
        services.AddSingleton<IRepository<KategoriParcaEslemesi>, EfRepository<KategoriParcaEslemesi>>();
        services.AddSingleton<KategoriBilgiServisi>();
        services.AddSingleton<AiOneriServisi>();

        return services;
    }
}
