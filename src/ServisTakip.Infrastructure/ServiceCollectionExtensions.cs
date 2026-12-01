using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure;

public static class ServiceCollectionExtensions
{
    /// <summary>Yapılandırmadaki bağlantı dizesinin anahtarı (User Secrets ya da ortam değişkeni ile verilir).</summary>
    public const string BaglantiAnahtari = "ConnectionStrings:ServisTakip";

    /// <summary>
    /// Veri erişimini kaydeder. <see cref="ServisTakipDbContext"/> doğrudan değil, işlem başına kısa ömürlü
    /// bağlam üreten <see cref="IDbContextFactory{TContext}"/> ile kullanılır (04 B6). Bağlantı dizesi
    /// eksikse uygulama açılışta anlaşılır bir hatayla durur; sır kaynak koda yazılmaz (G8).
    /// </summary>
    public static IServiceCollection AddServisTakipVeriErisimi(this IServiceCollection services, string? baglantiDizesi)
    {
        if (string.IsNullOrWhiteSpace(baglantiDizesi))
        {
            throw new InvalidOperationException(
                $"Veritabanı bağlantı dizesi bulunamadı. '{BaglantiAnahtari}' User Secrets ya da "
                + "ortam değişkeni (ConnectionStrings__ServisTakip) olarak verilmelidir.");
        }

        services.AddDbContextFactory<ServisTakipDbContext>(secenekler => secenekler.UseNpgsql(baglantiDizesi));
        return services;
    }
}
