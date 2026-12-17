using Microsoft.EntityFrameworkCore;
using ServisTakip.Application.Raporlar;
using ServisTakip.Domain.Enums;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure.Raporlar;

/// <summary>Rapor sorguları; her rapor tek (gruplu) sorgudur, satır başına ek sorgu yoktur (R5).</summary>
public sealed class EfRaporDeposu(IDbContextFactory<ServisTakipDbContext> fabrika) : IRaporDeposu
{
    public async Task<IReadOnlyList<OdemeKaydi>> OdemeleriGetirAsync(DateTime baslangicUtc, DateTime bitisUtcHaric, CancellationToken ct = default)
    {
        await using var baglam = await fabrika.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await baglam.Odemeler.AsNoTracking()
            .Where(o => o.Tarih >= baslangicUtc && o.Tarih < bitisUtcHaric)
            .OrderBy(o => o.Tarih)
            .Select(o => new OdemeKaydi(o.Tarih, o.Tur, o.Tutar))
            .ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<DurumAdedi>> AcikIsEmriSayilariAsync(DateTime baslangicUtc, DateTime bitisUtcHaric, CancellationToken ct = default)
    {
        await using var baglam = await fabrika.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await baglam.IsEmirleri.AsNoTracking()
            .Where(i => i.AcilisTarihi >= baslangicUtc && i.AcilisTarihi < bitisUtcHaric && i.Durum != IsEmriDurumu.TeslimEdildi)
            .GroupBy(i => i.Durum)
            .Select(g => new DurumAdedi(g.Key, g.Count()))
            .ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ParcaKullanimi>> ParcaKullanimlariAsync(
        DateTime baslangicUtc, DateTime bitisUtcHaric, int ilk, CancellationToken ct = default)
    {
        await using var baglam = await fabrika.CreateDbContextAsync(ct).ConfigureAwait(false);
        return await (
            from k in baglam.KullanilanParcalar.AsNoTracking()
            join i in baglam.IsEmirleri on k.IsEmriId equals i.Id
            join p in baglam.Parcalar on k.ParcaId equals p.Id
            where i.Sonuc == IsEmriSonucu.Onarildi && k.EklenmeTarihi >= baslangicUtc && k.EklenmeTarihi < bitisUtcHaric
            group k by new { p.Id, p.Ad } into g
            orderby g.Sum(x => x.Adet) descending, g.Key.Ad
            select new ParcaKullanimi(g.Key.Id, g.Key.Ad, g.Sum(x => x.Adet), g.Select(x => x.IsEmriId).Distinct().Count()))
            .Take(ilk)
            .ToListAsync(ct).ConfigureAwait(false);
    }
}
