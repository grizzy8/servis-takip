using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Hatalar;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Depolar;
using ServisTakip.Infrastructure.Persistence;
using ServisTakip.Infrastructure.Yonetim;

namespace ServisTakip.Tests.Persistence;

/// <summary>
/// Genel depo güncellemesi bayat bir kaydı (başkası aradan değiştirdi) yazmaya çalışırsa, kullanıcıya anlaşılır çakışma
/// hatası dönmeli ve araya giren değişiklik ezilmemeli.
/// </summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class EfRepositoryCakismaTests(PostgresFixture db)
{
    private IDbContextFactory<ServisTakipDbContext> Fabrika() =>
        new ServiceCollection().AddDbContextFactory<ServisTakipDbContext>(o => o.UseNpgsql(db.BaglantiDizesi))
            .BuildServiceProvider().GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();

    [Fact]
    public async Task UpdateAsync_staleParts_throwsConflictExceptionAndKeepsTheOtherChange()
    {
        var fabrika = Fabrika();
        var t = await db.TohumOlusturAsync();
        var depo = new EfParcaDeposu(fabrika);
        var parca = await depo.AddAsync(new Parca("Cakisma", "Ekran", 10m, 1, 30));
        var bayat = await depo.GetByIdAsync(parca.Id);
        await depo.StokIslemiAsync(parca.Id, p => p.StokGirisiYap(7, t.KullaniciId, DateTime.UtcNow));
        bayat!.KartBilgisiGuncelle("Yeni ad", "Ekran", null, 11m, 1, 30);

        var hata = await Assert.ThrowsAsync<EszamanliCakismaException>(() => depo.UpdateAsync(bayat));

        Assert.IsType<DbUpdateConcurrencyException>(hata.InnerException);
        Assert.Contains("başka bir kullanıcı", HataCevirici.Cevir(hata).KullaniciMesaji);
        await using var kontrol = db.YeniBaglam();
        var son = await kontrol.Parcalar.SingleAsync(p => p.Id == parca.Id);
        Assert.Equal((7, "Cakisma"), (son.StokMiktari, son.Ad));
    }

    [Fact]
    public async Task UpdateAsync_freshEntitySequentialEdits_keepWorking()
    {
        var depo = new EfParcaDeposu(Fabrika());
        var parca = await depo.AddAsync(new Parca("Ardisik", "Ekran", 10m, 1, 30));

        parca.KartBilgisiGuncelle("Birinci", "Ekran", null, 11m, 1, 30);
        await depo.UpdateAsync(parca);
        parca.KartBilgisiGuncelle("Ikinci", "Ekran", null, 12m, 1, 30);
        await depo.UpdateAsync(parca);

        await using var kontrol = db.YeniBaglam();
        Assert.Equal("Ikinci", (await kontrol.Parcalar.SingleAsync(p => p.Id == parca.Id)).Ad);
    }
}
