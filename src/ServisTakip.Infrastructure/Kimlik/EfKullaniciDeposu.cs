using Microsoft.EntityFrameworkCore;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure.Kimlik;

public sealed class EfKullaniciDeposu(IDbContextFactory<ServisTakipDbContext> fabrika) : IKullaniciDeposu
{
    public async Task<Kullanici?> IdIleBulAsync(int id, CancellationToken ct = default)
    {
        await using var baglam = await fabrika.CreateDbContextAsync(ct);
        return await baglam.Kullanicilar.AsNoTracking().SingleOrDefaultAsync(k => k.Id == id, ct);
    }

    public async Task<Kullanici?> KullaniciAdiylaBulAsync(string kullaniciAdi, CancellationToken ct = default)
    {
        await using var baglam = await fabrika.CreateDbContextAsync(ct);
        return await baglam.Kullanicilar.AsNoTracking().SingleOrDefaultAsync(k => k.KullaniciAdi == kullaniciAdi, ct);
    }
}
