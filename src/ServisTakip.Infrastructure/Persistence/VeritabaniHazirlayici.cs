using Microsoft.EntityFrameworkCore;

namespace ServisTakip.Infrastructure.Persistence;

/// <summary>
/// Uygulama açılışında şemayı güncel tutar: boş veritabanında tüm tabloları kurar, güncel olanda hiçbir şey yapmaz.
/// Böylece başka bir bilgisayarda (ya da bulut veritabanında) elle <c>dotnet ef</c> çalıştırmaya gerek kalmaz.
/// </summary>
public static class VeritabaniHazirlayici
{
    public static async Task SemayiGuncelleAsync(IDbContextFactory<ServisTakipDbContext> fabrika, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(fabrika);
        await using var baglam = await fabrika.CreateDbContextAsync(ct);
        await baglam.Database.MigrateAsync(ct);
    }
}
