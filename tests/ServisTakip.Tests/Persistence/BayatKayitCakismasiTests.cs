using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.Hatalar;
using ServisTakip.Application.Musteriler;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Cihazlar;
using ServisTakip.Infrastructure.Musteriler;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Tests.Persistence;

/// <summary>
/// B4: iki kullanıcı aynı kaydı formda açar; ilki kaydeder, ikincisi eski görüntüyle kaydetmeye çalışırsa reddedilir
/// ve ilkinin değişikliği ezilmez. (Yalnızca xmin yetmez: servis kaydı yeniden okuyup güncel xmin ile yazdığı için
/// formun açıldığı andaki sürüm açıkça karşılaştırılır.)
/// </summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class BayatKayitCakismasiTests(PostgresFixture db)
{
    private sealed record Ortam(MusteriServisi Musteri, CihazServisi Cihaz);

    private async Task<Ortam> KurAsync()
    {
        var baglanti = await db.YeniVeritabaniOlusturAsync();
        var provider = new ServiceCollection().AddServisTakipVeriErisimi(baglanti).BuildServiceProvider();
        var fabrika = provider.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();
        var musteriDeposu = new EfMusteriDeposu(fabrika);
        return new Ortam(new MusteriServisi(musteriDeposu), new CihazServisi(new EfCihazDeposu(fabrika), musteriDeposu));
    }

    [Fact]
    public async Task MusteriGuncelle_staleVersionAfterAnotherSave_isRejectedAndKeepsFirstChange()
    {
        var o = await KurAsync();
        var m = (await o.Musteri.EkleAsync("Ali Veli", "5321234567")).Musteri!;
        var penceredeAcilan = (await o.Musteri.GetirAsync(m.Id))!.Surum;

        await o.Musteri.GuncelleAsync(m.Id, "Ali Veli (1. pencere)", "5321234567", beklenenSurum: penceredeAcilan);

        await Assert.ThrowsAsync<EszamanliCakismaException>(() =>
            o.Musteri.GuncelleAsync(m.Id, "Ali Veli (2. pencere)", "5321234567", beklenenSurum: penceredeAcilan));
        Assert.Equal("Ali Veli (1. pencere)", (await o.Musteri.GetirAsync(m.Id))!.AdSoyad);
    }

    [Fact]
    public async Task MusteriGuncelle_freshVersion_saves()
    {
        var o = await KurAsync();
        var m = (await o.Musteri.EkleAsync("Ali Veli", "5321234567")).Musteri!;
        await o.Musteri.GuncelleAsync(m.Id, "Ali V. 1", "5321234567", beklenenSurum: (await o.Musteri.GetirAsync(m.Id))!.Surum);

        var sonuc = await o.Musteri.GuncelleAsync(m.Id, "Ali V. 2", "5321234567", beklenenSurum: (await o.Musteri.GetirAsync(m.Id))!.Surum);

        Assert.True(sonuc.Kaydedildi);
        Assert.Equal("Ali V. 2", (await o.Musteri.GetirAsync(m.Id))!.AdSoyad);
    }

    [Fact]
    public async Task TelefonGuncelle_staleVersionAfterAnotherSave_isRejectedAndKeepsFirstChange()
    {
        var o = await KurAsync();
        var musteriId = (await o.Musteri.EkleAsync("Ali Veli", "5321234567")).Musteri!.Id;
        var cihaz = (await o.Cihaz.TelefonEkleAsync(musteriId, "Apple", "iPhone 13")).Cihaz!;
        var penceredeAcilan = (await o.Cihaz.GetirAsync(cihaz.Id))!.Surum;

        await o.Cihaz.TelefonGuncelleAsync(cihaz.Id, "Apple", "iPhone 14", null, null, null, beklenenSurum: penceredeAcilan);

        await Assert.ThrowsAsync<EszamanliCakismaException>(() =>
            o.Cihaz.TelefonGuncelleAsync(cihaz.Id, "Apple", "iPhone 15", null, null, null, beklenenSurum: penceredeAcilan));
        Assert.Equal("iPhone 14", (await o.Cihaz.GetirAsync(cihaz.Id))!.Model);
    }

    [Fact]
    public async Task BilgisayarGuncelle_staleVersionAfterAnotherSave_isRejected()
    {
        var o = await KurAsync();
        var musteriId = (await o.Musteri.EkleAsync("Ali Veli", "5321234567")).Musteri!.Id;
        var cihaz = (await o.Cihaz.BilgisayarEkleAsync(musteriId, "Lenovo", "T14")).Cihaz!;
        var penceredeAcilan = (await o.Cihaz.GetirAsync(cihaz.Id))!.Surum;

        await o.Cihaz.BilgisayarGuncelleAsync(cihaz.Id, "Lenovo", "T14s", null, null, beklenenSurum: penceredeAcilan);

        await Assert.ThrowsAsync<EszamanliCakismaException>(() =>
            o.Cihaz.BilgisayarGuncelleAsync(cihaz.Id, "Lenovo", "T14 Gen3", null, null, beklenenSurum: penceredeAcilan));
    }
}
