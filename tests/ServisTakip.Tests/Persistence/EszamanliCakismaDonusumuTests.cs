using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Hatalar;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.IsEmirleri;
using ServisTakip.Infrastructure.Persistence;
using ServisTakip.Infrastructure.Yonetim;

namespace ServisTakip.Tests.Persistence;

/// <summary>
/// Kayıt sırasında EF'in eşzamanlılık hatası (<see cref="DbUpdateConcurrencyException"/>) kullanıcıya anlaşılır bir
/// çakışma mesajına dönüşmeli ve hiçbir şey yazılmamalı. Satır kilidi altında bu hata pratikte nadirdir; son güvence
/// olduğu için kaydetme anında hata fırlatan bir araya girici ile denenir.
/// </summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class EszamanliCakismaDonusumuTests(PostgresFixture db)
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private sealed class CakismaFirlatan : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default) =>
            throw new DbUpdateConcurrencyException("Test: başka işlem satırı değiştirdi.");
    }

    private IDbContextFactory<ServisTakipDbContext> CakismaliFabrika() =>
        new ServiceCollection()
            .AddDbContextFactory<ServisTakipDbContext>(o => o.UseNpgsql(db.BaglantiDizesi).AddInterceptors(new CakismaFirlatan()))
            .BuildServiceProvider()
            .GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();

    [Fact]
    public async Task Calistirici_concurrencyFailureOnSave_becomesConflictExceptionAndWritesNothing()
    {
        var t = await db.TohumOlusturAsync();
        var isEmri = IsEmri.Ac($"C-{Guid.NewGuid():N}"[..20], t.TelefonId, t.KullaniciId, "Şarj", true, true, 0m, false, Simdi);
        await using (var hazirlik = db.YeniBaglam())
        {
            hazirlik.Add(isEmri);
            await hazirlik.SaveChangesAsync();
        }

        var calistirici = new EfKilitliIsEmriCalistirici(CakismaliFabrika());

        var hata = await Assert.ThrowsAsync<EszamanliCakismaException>(() =>
            calistirici.CalistirAsync(isEmri.Id, k =>
            {
                k.IsEmri.TeknisyenAta(t.KullaniciId);
                return 1;
            }));

        Assert.IsType<DbUpdateConcurrencyException>(hata.InnerException);
        Assert.Contains("başka bir kullanıcı", HataCevirici.Cevir(hata).KullaniciMesaji);
        await using var kontrol = db.YeniBaglam();
        Assert.Null((await kontrol.IsEmirleri.SingleAsync(i => i.Id == isEmri.Id)).TeknisyenId);
    }

    [Fact]
    public async Task ParcaDeposu_concurrencyFailureOnSave_becomesConflictExceptionAndWritesNothing()
    {
        var t = await db.TohumOlusturAsync();
        var parca = new Parca("Çakışma Parçası", "Ekran", 100m, 1, 30);
        await using (var hazirlik = db.YeniBaglam())
        {
            hazirlik.Add(parca);
            await hazirlik.SaveChangesAsync();
        }

        var depo = new EfParcaDeposu(CakismaliFabrika());

        var hata = await Assert.ThrowsAsync<EszamanliCakismaException>(() =>
            depo.StokIslemiAsync(parca.Id, p => p.StokGirisiYap(5, t.KullaniciId, Simdi)));

        Assert.IsType<DbUpdateConcurrencyException>(hata.InnerException);
        await using var kontrol = db.YeniBaglam();
        Assert.Equal(0, (await kontrol.Parcalar.SingleAsync(p => p.Id == parca.Id)).StokMiktari);
        Assert.Empty(await kontrol.StokHareketleri.Where(h => h.ParcaId == parca.Id).ToListAsync());
    }
}
