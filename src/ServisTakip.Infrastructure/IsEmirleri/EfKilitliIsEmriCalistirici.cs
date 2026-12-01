using Microsoft.EntityFrameworkCore;
using ServisTakip.Application.Hatalar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Domain;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure.IsEmirleri;

public sealed class EfKilitliIsEmriCalistirici(IDbContextFactory<ServisTakipDbContext> fabrika) : IKilitliIsEmriCalistirici
{
    // Kütüphane kodu: devam eden kısım arayüz iş parçacığına dönmesin diye tüm await'lerde ConfigureAwait(false).
    // Eşzamanlı geri çağrı ve kilit altındaki yazma işlemleri bu yüzden havuz iş parçacığında çalışır, arayüzü dondurmaz.
    public async Task<T> CalistirAsync<T>(int isEmriId, Func<KilitliIsEmri, T> islem, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(islem);

        await using var baglam = await fabrika.CreateDbContextAsync(ct).ConfigureAwait(false);
        await using var transaction = await baglam.Database.BeginTransactionAsync(ct).ConfigureAwait(false);

        // Satır kilidi: aynı iş emrine gelen diğer işlemler bu transaction bitene kadar burada bekler.
        // Kilit alındıktan sonra okunduğu için aşağıdaki veri en güncel (commit edilmiş) hâldir.
        await baglam.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT \"Id\" FROM \"IsEmri\" WHERE \"Id\" = {isEmriId} FOR UPDATE", ct).ConfigureAwait(false);

        var isEmri = await baglam.IsEmirleri.SingleOrDefaultAsync(i => i.Id == isEmriId, ct).ConfigureAwait(false)
            ?? throw new DomainKuraliException("İş emri bulunamadı.");

        var parcalar = await baglam.KullanilanParcalar.Where(p => p.IsEmriId == isEmriId).ToListAsync(ct).ConfigureAwait(false);
        var hizmetler = await baglam.IsEmriHizmetleri.Where(h => h.IsEmriId == isEmriId).ToListAsync(ct).ConfigureAwait(false);
        var odemeler = await baglam.Odemeler.Where(o => o.IsEmriId == isEmriId).ToListAsync(ct).ConfigureAwait(false);

        var sonuc = islem(new KilitliIsEmri(isEmri, parcalar, hizmetler, odemeler, new EfKilitliKayitlar(baglam)));

        try
        {
            await baglam.SaveChangesAsync(ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException hata)
        {
            throw new EszamanliCakismaException(hata);
        }

        return sonuc;
    }
}
