using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.Musteriler;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Cihazlar;
using ServisTakip.Infrastructure.Musteriler;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Tests.Persistence;

/// <summary>C1-C5 gercek PostgreSQL uzerinde: TPH okuma, IMEI/seri tekrar, sahip degismezligi.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class CihazDeposuTests(PostgresFixture db)
{
    private sealed record Ortam(CihazServisi Cihaz, MusteriServisi Musteri, EfCihazDeposu Depo);

    private async Task<Ortam> KurAsync()
    {
        var baglanti = await db.YeniVeritabaniOlusturAsync();
        var provider = new ServiceCollection().AddServisTakipVeriErisimi(baglanti).BuildServiceProvider();
        var fabrika = provider.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();
        var musteriDeposu = new EfMusteriDeposu(fabrika);
        var cihazDeposu = new EfCihazDeposu(fabrika);
        return new Ortam(new CihazServisi(cihazDeposu, musteriDeposu), new MusteriServisi(musteriDeposu), cihazDeposu);
    }

    private static async Task<int> MusteriAsync(Ortam o, string ad = "Ali Veli", string tel = "5321234567") =>
        (await o.Musteri.EkleAsync(ad, tel)).Musteri!.Id;

    [Fact]
    public async Task AddAndGetById_returnsCorrectDerivedTypesWithTheirFields()
    {
        var o = await KurAsync();
        var m = await MusteriAsync(o);

        var tel = (await o.Cihaz.TelefonEkleAsync(m, "Apple", "iPhone", "111111111111111", "222222222222222", "sn1")).Cihaz!;
        var pc = (await o.Cihaz.BilgisayarEkleAsync(m, "Lenovo", "T14", "abc", "16 GB")).Cihaz!;

        var okunanTel = Assert.IsType<Telefon>(await o.Depo.GetByIdAsync(tel.Id));
        var okunanPc = Assert.IsType<Bilgisayar>(await o.Depo.GetByIdAsync(pc.Id));
        Assert.Equal("222222222222222", okunanTel.Imei2);
        Assert.Equal("SN1", okunanTel.SeriNo);
        Assert.Equal("16 GB", okunanPc.DonanimNotu);
    }

    [Fact]
    public async Task TekrarBul_matchesImei1Imei2AndSerial_acrossBothSlots()
    {
        var o = await KurAsync();
        var m = await MusteriAsync(o);
        var ilk = (await o.Cihaz.TelefonEkleAsync(m, "Apple", "iPhone", "111111111111111", "222222222222222")).Cihaz!;
        var pc = (await o.Cihaz.BilgisayarEkleAsync(m, "Lenovo", "T14", "SN-9")).Cihaz!;

        var imei2Eslesme = await o.Depo.TekrarBulAsync("222222222222222", null, null, null);
        var capraz = await o.Depo.TekrarBulAsync(null, "111111111111111", null, null);
        var seriEslesme = await o.Depo.TekrarBulAsync(null, null, "SN-9", null);
        var kendisiHaric = await o.Depo.TekrarBulAsync("111111111111111", null, null, ilk.Id);
        var hicbiri = await o.Depo.TekrarBulAsync(null, null, null, null);

        Assert.Equal(ilk.Id, Assert.Single(imei2Eslesme).Id);
        Assert.Equal(ilk.Id, Assert.Single(capraz).Id);
        Assert.Equal(pc.Id, Assert.Single(seriEslesme).Id);
        Assert.Empty(kendisiHaric);
        Assert.Empty(hicbiri);
    }

    [Fact]
    public async Task Servis_duplicateImeiWarnsEvenAcrossDifferentCustomers()
    {
        var o = await KurAsync();
        var a = await MusteriAsync(o, "Ali", "5321110001");
        var b = await MusteriAsync(o, "Veli", "5321110002");
        await o.Cihaz.TelefonEkleAsync(a, "Apple", "iPhone", "111111111111111");

        var uyari = await o.Cihaz.TelefonEkleAsync(b, "Apple", "iPhone", "111111111111111");

        Assert.False(uyari.Kaydedildi);
        Assert.Equal(a, Assert.Single(uyari.TekrarEdenCihazlar).MusteriId);
    }

    [Fact]
    public async Task Update_persistsChangesAndOwnerStaysTheSame()
    {
        var o = await KurAsync();
        var a = await MusteriAsync(o, "Ali", "5321110001");
        await MusteriAsync(o, "Veli", "5321110002");
        var tel = (await o.Cihaz.TelefonEkleAsync(a, "Apple", "iPhone 13", "111111111111111")).Cihaz!;

        await o.Cihaz.TelefonGuncelleAsync(tel.Id, "Apple", "iPhone 14", "333333333333333", null, "x1");

        var son = Assert.IsType<Telefon>(await o.Depo.GetByIdAsync(tel.Id));
        Assert.Equal("iPhone 14", son.Model);
        Assert.Equal("333333333333333", son.Imei1);
        Assert.Equal("X1", son.SeriNo);
        Assert.Equal(a, son.MusteriId);
    }

    [Fact]
    public async Task MusteriCihazlari_filtersByCustomerAndActiveFlag()
    {
        var o = await KurAsync();
        var a = await MusteriAsync(o, "Ali", "5321110001");
        var b = await MusteriAsync(o, "Veli", "5321110002");
        await o.Cihaz.TelefonEkleAsync(a, "Apple", "A1");
        var pasif = (await o.Cihaz.BilgisayarEkleAsync(a, "Lenovo", "A2")).Cihaz!;
        pasif.Pasiflestir();
        await o.Depo.UpdateAsync(pasif);
        await o.Cihaz.TelefonEkleAsync(b, "Apple", "B1");

        var aktifler = await o.Cihaz.MusteriCihazlariAsync(a);
        var hepsi = await o.Cihaz.MusteriCihazlariAsync(a, yalnizcaAktif: false);

        Assert.Equal(["A1"], aktifler.Select(c => c.Model));
        Assert.Equal(2, hepsi.Count);
    }
}
