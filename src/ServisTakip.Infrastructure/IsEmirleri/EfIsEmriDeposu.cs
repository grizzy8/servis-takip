using Microsoft.EntityFrameworkCore;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Depolar;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure.IsEmirleri;

public sealed class EfIsEmriDeposu(IDbContextFactory<ServisTakipDbContext> fabrika)
    : EfRepository<IsEmri>(fabrika), IIsEmriDeposu
{
    // Sıra adı sabit bir sabittir (kullanıcı girdisi değil); SqlQueryRaw bu yüzden güvenlidir.
    private const string SonrakiNumaraSql =
        $"SELECT nextval('\"{ServisTakipDbContext.IsEmriNoSirasi}\"') AS \"Value\"";

    public async Task<long> SiradakiNumaraAsync(CancellationToken ct = default)
    {
        await using var baglam = await Fabrika.CreateDbContextAsync(ct);
        return await baglam.Database.SqlQueryRaw<long>(SonrakiNumaraSql).SingleAsync(ct);
    }

    public async Task<IReadOnlyList<GarantiKalemi>> GarantiKalemleriAsync(int isEmriId, CancellationToken ct = default)
    {
        await using var baglam = await Fabrika.CreateDbContextAsync(ct);

        var parcalar = await (
            from k in baglam.KullanilanParcalar.AsNoTracking()
            join p in baglam.Parcalar.AsNoTracking() on k.ParcaId equals p.Id
            where k.IsEmriId == isEmriId
            orderby k.Id
            select new GarantiKalemi(p.Ad, k.GarantiGun)).ToListAsync(ct);

        var hizmetler = await (
            from h in baglam.IsEmriHizmetleri.AsNoTracking()
            join hk in baglam.HizmetKalemleri.AsNoTracking() on h.HizmetKalemiId equals hk.Id
            where h.IsEmriId == isEmriId
            orderby h.Id
            select new GarantiKalemi(hk.Ad, h.GarantiGun)).ToListAsync(ct);

        return [.. parcalar, .. hizmetler];
    }
}
