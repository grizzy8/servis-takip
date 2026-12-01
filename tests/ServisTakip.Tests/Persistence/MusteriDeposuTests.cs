using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Musteriler;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Musteriler;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Tests.Persistence;

/// <summary>M1/M3 gercek PostgreSQL uzerinde: arama, Turkce harf duyarsizligi, telefon bulma, pasiflik.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class MusteriDeposuTests(PostgresFixture db)
{
    private async Task<(EfMusteriDeposu Depo, MusteriServisi Servis)> KurAsync()
    {
        var baglanti = await db.YeniVeritabaniOlusturAsync();
        var provider = new ServiceCollection().AddServisTakipVeriErisimi(baglanti).BuildServiceProvider();
        var depo = new EfMusteriDeposu(provider.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>());
        return (depo, new MusteriServisi(depo));
    }

    [Fact]
    public async Task AddAndGetById_roundTripsAllFields()
    {
        var (depo, _) = await KurAsync();
        var musteri = new Musteri("Ayşe Yılmaz", "0532 123 45 67");
        musteri.IletisimNotuGuncelle("ayse@example.com", "Sabah aranmasın");

        await depo.AddAsync(musteri);
        var okunan = await depo.GetByIdAsync(musteri.Id);

        Assert.True(musteri.Id > 0);
        Assert.Equal("Ayşe Yılmaz", okunan!.AdSoyad);
        Assert.Equal("5321234567", okunan.TelefonNorm);
        Assert.Equal("ayse@example.com", okunan.Eposta);
        Assert.Equal("Sabah aranmasın", okunan.Not);
    }

    [Fact]
    public async Task Update_persistsChangesIncludingRecomputedSearchFields()
    {
        var (depo, _) = await KurAsync();
        var musteri = await depo.AddAsync(new Musteri("Ali Veli", "5321234567"));

        var okunan = (await depo.GetByIdAsync(musteri.Id))!;
        okunan.AdSoyadDegistir("Işık Şahin");
        okunan.TelefonDegistir("+90 555 111 22 33");
        await depo.UpdateAsync(okunan);

        var son = (await depo.GetByIdAsync(musteri.Id))!;
        Assert.Equal("Işık Şahin", son.AdSoyad);
        Assert.Equal("isik sahin", son.AramaAdi);
        Assert.Equal("5551112233", son.TelefonNorm);
    }

    [Fact]
    public async Task Ara_turkishCaseInsensitiveNameSearch_matchesBothDirections()
    {
        var (depo, servis) = await KurAsync();
        await depo.AddAsync(new Musteri("Işık Demir", "5321110001"));
        await depo.AddAsync(new Musteri("Ali Veli", "5321110002"));

        var buyuk = await servis.AraAsync("IŞIK");
        var kucuk = await servis.AraAsync("ışık");
        var parca = await servis.AraAsync("demir");

        Assert.Equal("Işık Demir", Assert.Single(buyuk).AdSoyad);
        Assert.Equal("Işık Demir", Assert.Single(kucuk).AdSoyad);
        Assert.Equal("Işık Demir", Assert.Single(parca).AdSoyad);
    }

    [Fact]
    public async Task Ara_phoneSearchInAnyFormatAndPartial_findsCustomer()
    {
        var (depo, servis) = await KurAsync();
        await depo.AddAsync(new Musteri("Ali Veli", "0532 123 45 67"));
        await depo.AddAsync(new Musteri("Veli Can", "0555 000 00 00"));

        Assert.Equal("Ali Veli", Assert.Single(await servis.AraAsync("+90 532 123 45 67")).AdSoyad);
        Assert.Equal("Ali Veli", Assert.Single(await servis.AraAsync("532 123")).AdSoyad);
        Assert.Equal("Ali Veli", Assert.Single(await servis.AraAsync("0532")).AdSoyad);
    }

    [Fact]
    public async Task Ara_percentAndUnderscoreAreLiteralNotWildcards()
    {
        var (depo, servis) = await KurAsync();
        await depo.AddAsync(new Musteri("Ali Veli", "5321110001"));

        Assert.Empty(await servis.AraAsync("a%i"));
        Assert.Empty(await servis.AraAsync("a_i"));
    }

    [Fact]
    public async Task Ara_inactiveHiddenByDefaultButVisibleOnRequest()
    {
        var (depo, servis) = await KurAsync();
        var pasif = await depo.AddAsync(new Musteri("Eski Müşteri", "5321110009"));
        pasif.Pasiflestir();
        await depo.UpdateAsync(pasif);

        Assert.Empty(await servis.AraAsync("eski"));
        Assert.Single(await servis.AraAsync("eski", yalnizcaAktif: false));
    }

    [Fact]
    public async Task Ara_blankQuery_listsAllOrderedByNameWithinLimit()
    {
        var (depo, servis) = await KurAsync();
        await depo.AddAsync(new Musteri("Zeynep", "5321110001"));
        await depo.AddAsync(new Musteri("Ahmet", "5321110002"));

        var liste = await servis.AraAsync(null);

        Assert.Equal(["Ahmet", "Zeynep"], liste.Select(m => m.AdSoyad));
    }

    [Fact]
    public async Task Servis_duplicatePhoneWarningWorksAgainstRealDatabase()
    {
        var (_, servis) = await KurAsync();
        await servis.EkleAsync("Ali Veli", "0532 123 45 67");

        var uyari = await servis.EkleAsync("Başka Biri", "+90 532 123 45 67");
        var onayli = await servis.EkleAsync("Başka Biri", "+90 532 123 45 67", tekrarTelefonuOnayla: true);

        Assert.False(uyari.Kaydedildi);
        Assert.Equal("Ali Veli", Assert.Single(uyari.AyniTelefonluMusteriler).AdSoyad);
        Assert.True(onayli.Kaydedildi);
    }

    [Fact]
    public async Task Servis_unconfirmedUpdateWithDuplicatePhone_leavesStoredCustomerUntouched()
    {
        var (depo, servis) = await KurAsync();
        await servis.EkleAsync("Ali", "5321234567");
        var veli = (await servis.EkleAsync("Veli", "5559998877")).Musteri!;

        var sonuc = await servis.GuncelleAsync(veli.Id, "Veli Yeni", "0532 123 45 67");

        Assert.False(sonuc.Kaydedildi);
        var saklanan = (await depo.GetByIdAsync(veli.Id))!;
        Assert.Equal("Veli", saklanan.AdSoyad);
        Assert.Equal("5559998877", saklanan.TelefonNorm);
    }
}
