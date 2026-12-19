using Microsoft.EntityFrameworkCore;
using ServisTakip.Application.Depolar;
using ServisTakip.Application.Hatalar;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure.Depolar;

/// <summary>
/// Genel EF Core deposu. Her çağrı kendi kısa ömürlü <see cref="ServisTakipDbContext"/> bağlamını açar
/// (docs/gereksinimler.md B6); nesneler çağrılar arasında izlenmez, güncelleme "ayrık nesne" olarak yazılır.
/// </summary>
public class EfRepository<T>(IDbContextFactory<ServisTakipDbContext> fabrika) : IRepository<T>
    where T : class
{
    protected IDbContextFactory<ServisTakipDbContext> Fabrika { get; } = fabrika;

    public async Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        await using var baglam = await Fabrika.CreateDbContextAsync(ct);
        return await baglam.Set<T>().FindAsync([id], ct);
    }

    public async Task<IReadOnlyList<T>> ListAsync(CancellationToken ct = default)
    {
        await using var baglam = await Fabrika.CreateDbContextAsync(ct);
        return await baglam.Set<T>().AsNoTracking().ToListAsync(ct);
    }

    public async Task<T> AddAsync(T varlik, CancellationToken ct = default)
    {
        await using var baglam = await Fabrika.CreateDbContextAsync(ct);
        baglam.Set<T>().Add(varlik);
        await baglam.SaveChangesAsync(ct);
        return varlik;
    }

    public async Task UpdateAsync(T varlik, CancellationToken ct = default)
    {
        await using var baglam = await Fabrika.CreateDbContextAsync(ct);
        baglam.Set<T>().Update(varlik);
        try
        {
            await baglam.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException hata)
        {
            // Eşzamanlılık belirteci olan varlıkta (örn. xmin) kayıt, okunduktan sonra başkası tarafından değiştirilmiştir.
            throw new EszamanliCakismaException(hata);
        }
    }
}
