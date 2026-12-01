using Microsoft.EntityFrameworkCore;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Enums;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure.Yonetim;

public sealed class EfAcikIsEmriSorgusu(IDbContextFactory<ServisTakipDbContext> fabrika) : IAcikIsEmriSorgusu
{
    public async Task<int> TeknisyeninAsync(int kullaniciId, CancellationToken ct = default)
    {
        await using var baglam = await fabrika.CreateDbContextAsync(ct);
        return await baglam.IsEmirleri.CountAsync(i => i.TeknisyenId == kullaniciId && i.Durum != IsEmriDurumu.TeslimEdildi, ct);
    }

    public async Task<int> MusterininAsync(int musteriId, CancellationToken ct = default)
    {
        await using var baglam = await fabrika.CreateDbContextAsync(ct);
        return await baglam.IsEmirleri.CountAsync(
            i => i.Durum != IsEmriDurumu.TeslimEdildi
                 && baglam.Cihazlar.Any(c => c.Id == i.CihazId && c.MusteriId == musteriId), ct);
    }

    public async Task<int> CihazinAsync(int cihazId, CancellationToken ct = default)
    {
        await using var baglam = await fabrika.CreateDbContextAsync(ct);
        return await baglam.IsEmirleri.CountAsync(i => i.CihazId == cihazId && i.Durum != IsEmriDurumu.TeslimEdildi, ct);
    }
}
