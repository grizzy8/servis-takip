using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Tests.Persistence;

/// <summary>Veri erisimi DI kaydi (docs/gereksinimler.md B6: DbContext islem basina kisa omurlu, IDbContextFactory ile).</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class VeriErisimiKayitTests(PostgresFixture db)
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AddServisTakipVeriErisimi_blankConnectionString_failsFastWithClearMessage(string? baglanti)
    {
        var hata = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddServisTakipVeriErisimi(baglanti));

        Assert.Contains("ConnectionStrings:ServisTakip", hata.Message);
    }

    [Fact]
    public void AddServisTakipVeriErisimi_registersFactoryThatReturnsSeparateContexts()
    {
        var services = new ServiceCollection().AddServisTakipVeriErisimi(db.BaglantiDizesi);
        using var provider = services.BuildServiceProvider();
        var fabrika = provider.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();

        using var birinci = fabrika.CreateDbContext();
        using var ikinci = fabrika.CreateDbContext();

        Assert.NotSame(birinci, ikinci);
    }

    [Fact]
    public async Task FactoryContext_canQueryTheMigratedDatabase()
    {
        var services = new ServiceCollection().AddServisTakipVeriErisimi(db.BaglantiDizesi);
        await using var provider = services.BuildServiceProvider();
        var fabrika = provider.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();

        await using var baglam = await fabrika.CreateDbContextAsync();

        Assert.True(await baglam.Database.CanConnectAsync());
        Assert.Empty(await baglam.Database.GetPendingMigrationsAsync());
        Assert.NotEmpty(await baglam.Database.GetAppliedMigrationsAsync());
        await baglam.Kullanicilar.AsNoTracking().ToListAsync(); // şema ile eşleme uyumlu: sorgu hata vermez
    }
}
