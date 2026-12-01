using Microsoft.EntityFrameworkCore;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Depolar;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure.Yonetim;

public sealed class EfKullaniciYonetimDeposu(IDbContextFactory<ServisTakipDbContext> fabrika)
    : EfRepository<Kullanici>(fabrika), IKullaniciYonetimDeposu
{
    public async Task<bool> KullaniciAdiVarMiAsync(string kullaniciAdi, CancellationToken ct = default)
    {
        await using var baglam = await Fabrika.CreateDbContextAsync(ct);
        return await baglam.Kullanicilar.AnyAsync(k => k.KullaniciAdi == kullaniciAdi, ct);
    }

    public async Task<int> AktifYoneticiSayisiAsync(CancellationToken ct = default)
    {
        await using var baglam = await Fabrika.CreateDbContextAsync(ct);
        return await baglam.Kullanicilar.CountAsync(k => k.Aktif && k.Rol == Rol.Yonetici, ct);
    }
}
