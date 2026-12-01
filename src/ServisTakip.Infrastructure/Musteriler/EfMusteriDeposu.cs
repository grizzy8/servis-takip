using Microsoft.EntityFrameworkCore;
using ServisTakip.Application.Musteriler;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Depolar;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure.Musteriler;

public sealed class EfMusteriDeposu(IDbContextFactory<ServisTakipDbContext> fabrika)
    : EfRepository<Musteri>(fabrika), IMusteriDeposu
{
    public async Task<IReadOnlyList<Musteri>> TelefonlaBulAsync(string telefonNorm, CancellationToken ct = default)
    {
        await using var baglam = await Fabrika.CreateDbContextAsync(ct);
        return await baglam.Musteriler.AsNoTracking()
            .Where(m => m.TelefonNorm == telefonNorm)
            .OrderBy(m => m.Id)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Musteri>> AraAsync(
        MusteriAramaSorgusu sorgu, bool yalnizcaAktif, int enCok, CancellationToken ct = default)
    {
        await using var baglam = await Fabrika.CreateDbContextAsync(ct);
        var sorgulanabilir = baglam.Musteriler.AsNoTracking();

        if (yalnizcaAktif)
        {
            sorgulanabilir = sorgulanabilir.Where(m => m.Aktif);
        }

        // Contains, EF tarafından LIKE kaçışıyla çevrilir: "%" ve "_" joker değil, düz karakterdir.
        sorgulanabilir = sorgu.Tur switch
        {
            MusteriAramaTuru.Ad => sorgulanabilir.Where(m => m.AramaAdi.Contains(sorgu.Deger)),
            MusteriAramaTuru.Telefon => sorgulanabilir.Where(m => m.TelefonNorm.Contains(sorgu.Deger)),
            _ => sorgulanabilir,
        };

        return await sorgulanabilir.OrderBy(m => m.AramaAdi).ThenBy(m => m.Id).Take(enCok).ToListAsync(ct);
    }
}
