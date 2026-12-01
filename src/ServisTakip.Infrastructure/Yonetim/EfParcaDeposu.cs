using Microsoft.EntityFrameworkCore;
using ServisTakip.Application.Hatalar;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Depolar;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure.Yonetim;

public sealed class EfParcaDeposu(IDbContextFactory<ServisTakipDbContext> fabrika)
    : EfRepository<Parca>(fabrika), IParcaDeposu
{
    public async Task<StokHareketi> StokIslemiAsync(int parcaId, Func<Parca, StokHareketi> islem, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(islem);

        await using var baglam = await Fabrika.CreateDbContextAsync(ct);
        await using var transaction = await baglam.Database.BeginTransactionAsync(ct);

        // İş emri tarafı da parça satırını kilitler (kilit sırası: IsEmri, sonra Parca); burada yalnızca parça var.
        await baglam.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT \"Id\" FROM \"Parca\" WHERE \"Id\" = {parcaId} FOR UPDATE", ct);

        var parca = await baglam.Parcalar.SingleOrDefaultAsync(p => p.Id == parcaId, ct)
            ?? throw new DomainKuraliException("Parça bulunamadı.");

        var hareket = islem(parca);
        baglam.StokHareketleri.Add(hareket);

        try
        {
            await baglam.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException hata)
        {
            throw new EszamanliCakismaException(hata);
        }

        return hareket;
    }

    public async Task<IReadOnlyList<Parca>> KritikStoktakilerAsync(CancellationToken ct = default)
    {
        await using var baglam = await Fabrika.CreateDbContextAsync(ct);
        return await baglam.Parcalar.AsNoTracking()
            .Where(p => p.Aktif && p.StokMiktari <= p.KritikStokEsigi)
            .OrderBy(p => p.Ad)
            .ToListAsync(ct);
    }
}
