using Microsoft.EntityFrameworkCore;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Depolar;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure.Cihazlar;

public sealed class EfCihazDeposu(IDbContextFactory<ServisTakipDbContext> fabrika)
    : EfRepository<Cihaz>(fabrika), ICihazDeposu
{
    public async Task<IReadOnlyList<Cihaz>> TekrarBulAsync(
        string? imei1, string? imei2, string? seriNo, int? haricCihazId, CancellationToken ct = default)
    {
        var imeiler = new[] { imei1, imei2 }.OfType<string>().Distinct().ToList();
        if (imeiler.Count == 0 && seriNo is null)
        {
            return [];
        }

        await using var baglam = await Fabrika.CreateDbContextAsync(ct);

        // IMEI yalnızca telefonlarda, seri no her cihazda olduğu için iki ayrı sorgu birleştirilir.
        var imeiEslesenler = imeiler.Count == 0
            ? []
            : await baglam.Cihazlar.OfType<Telefon>().AsNoTracking()
                .Where(t => (t.Imei1 != null && imeiler.Contains(t.Imei1)) || (t.Imei2 != null && imeiler.Contains(t.Imei2)))
                .ToListAsync<Cihaz>(ct);

        var seriEslesenler = seriNo is null
            ? []
            : await baglam.Cihazlar.AsNoTracking().Where(c => c.SeriNo == seriNo).ToListAsync(ct);

        return imeiEslesenler.Concat(seriEslesenler)
            .Where(c => c.Id != haricCihazId)
            .DistinctBy(c => c.Id)
            .OrderBy(c => c.Id)
            .ToList();
    }

    public async Task<IReadOnlyList<Cihaz>> MusteriCihazlariAsync(int musteriId, bool yalnizcaAktif, CancellationToken ct = default)
    {
        await using var baglam = await Fabrika.CreateDbContextAsync(ct);
        var sorgu = baglam.Cihazlar.AsNoTracking().Where(c => c.MusteriId == musteriId);
        if (yalnizcaAktif)
        {
            sorgu = sorgu.Where(c => c.Aktif);
        }

        return await sorgu.OrderBy(c => c.Id).ToListAsync(ct);
    }
}
