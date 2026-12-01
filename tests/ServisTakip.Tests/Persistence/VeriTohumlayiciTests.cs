using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Kimlik;
using ServisTakip.Infrastructure.Persistence;
using ServisTakip.Infrastructure.Tohum;

namespace ServisTakip.Tests.Persistence;

/// <summary>Seed: kategoriler idempotent, ilk yonetici yalniz bos tabloda ve yalniz yapilandirma varsa (her test izole veritabaninda).</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class VeriTohumlayiciTests(PostgresFixture db)
{
    private static readonly TohumSecenekleri YoneticisizSecenek = new(null, null);

    private sealed record Ortam(IDbContextFactory<ServisTakipDbContext> Fabrika, VeriTohumlayici Tohumlayici, BCryptParolaOzetleyici Ozetleyici);

    private async Task<Ortam> KurAsync()
    {
        var baglanti = await db.YeniVeritabaniOlusturAsync();
        var provider = new ServiceCollection().AddServisTakipVeriErisimi(baglanti).BuildServiceProvider();
        var fabrika = provider.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();
        var ozetleyici = new BCryptParolaOzetleyici(maliyet: 4);
        return new Ortam(fabrika, new VeriTohumlayici(fabrika, ozetleyici, NullLogger<VeriTohumlayici>.Instance), ozetleyici);
    }

    [Fact]
    public async Task Tohumla_createsCategoriesWithPositiveDurationsAndPartMappings()
    {
        var o = await KurAsync();

        await o.Tohumlayici.TohumlaAsync(YoneticisizSecenek);

        await using var baglam = o.Fabrika.CreateDbContext();
        var kategoriler = await baglam.ArizaKategorileri.ToListAsync();
        Assert.Contains(kategoriler, k => k.Ad == "Ekran");
        Assert.Contains(kategoriler, k => k.Ad == "Batarya");
        Assert.Contains(kategoriler, k => k.Ad == "Şarj soketi");
        Assert.Contains(kategoriler, k => k.Ad == "Sıvı teması");
        Assert.Contains(kategoriler, k => k.Ad == "Yazılım");
        Assert.Contains(kategoriler, k => k.Ad == "Anakart");
        Assert.All(kategoriler, k => Assert.True(k.TahminiSureSaat > 0));
        Assert.True(await baglam.KategoriParcaEslemeleri.AnyAsync());
    }

    [Fact]
    public async Task Tohumla_runTwice_createsNoDuplicates()
    {
        var o = await KurAsync();
        await o.Tohumlayici.TohumlaAsync(YoneticisizSecenek);
        await using var once = o.Fabrika.CreateDbContext();
        var kategoriSayisi = await once.ArizaKategorileri.CountAsync();
        var eslemeSayisi = await once.KategoriParcaEslemeleri.CountAsync();

        await o.Tohumlayici.TohumlaAsync(YoneticisizSecenek);

        await using var sonra = o.Fabrika.CreateDbContext();
        Assert.Equal(kategoriSayisi, await sonra.ArizaKategorileri.CountAsync());
        Assert.Equal(eslemeSayisi, await sonra.KategoriParcaEslemeleri.CountAsync());
    }

    [Fact]
    public async Task Tohumla_doesNotOverwriteEditedCategoryDuration()
    {
        var o = await KurAsync();
        await o.Tohumlayici.TohumlaAsync(YoneticisizSecenek);
        await using (var duzenle = o.Fabrika.CreateDbContext())
        {
            var ekran = await duzenle.ArizaKategorileri.SingleAsync(k => k.Ad == "Ekran");
            ekran.TahminiSureDegistir(7);
            await duzenle.SaveChangesAsync();
        }

        await o.Tohumlayici.TohumlaAsync(YoneticisizSecenek);

        await using var kontrol = o.Fabrika.CreateDbContext();
        Assert.Equal(7, (await kontrol.ArizaKategorileri.SingleAsync(k => k.Ad == "Ekran")).TahminiSureSaat);
    }

    [Fact]
    public async Task Tohumla_emptyUserTableWithConfig_createsHashedManager()
    {
        var o = await KurAsync();

        await o.Tohumlayici.TohumlaAsync(new TohumSecenekleri("Yonetici", "UzunBirParola1"));

        await using var baglam = o.Fabrika.CreateDbContext();
        var yonetici = await baglam.Kullanicilar.SingleAsync();
        Assert.Equal("yonetici", yonetici.KullaniciAdi);
        Assert.Equal(Rol.Yonetici, yonetici.Rol);
        Assert.True(yonetici.Aktif);
        Assert.DoesNotContain("UzunBirParola1", yonetici.ParolaHash);
        Assert.True(o.Ozetleyici.Dogrula("UzunBirParola1", yonetici.ParolaHash));
    }

    [Fact]
    public async Task Tohumla_whenAnyUserExists_doesNotCreateManager()
    {
        var o = await KurAsync();
        await using (var ekle = o.Fabrika.CreateDbContext())
        {
            ekle.Kullanicilar.Add(new Kullanici("mevcut", o.Ozetleyici.Ozetle("baskaParola1"), "Mevcut", Rol.Resepsiyon));
            await ekle.SaveChangesAsync();
        }

        await o.Tohumlayici.TohumlaAsync(new TohumSecenekleri("yonetici", "UzunBirParola1"));

        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Equal("mevcut", (await baglam.Kullanicilar.SingleAsync()).KullaniciAdi);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("yonetici", null)]
    [InlineData(null, "UzunBirParola1")]
    [InlineData("yonetici", "kisa")]
    [InlineData("Ali Veli", "UzunBirParola1")]
    public async Task Tohumla_missingOrInvalidConfig_createsNoManagerAndDoesNotThrow(string? ad, string? parola)
    {
        var o = await KurAsync();

        await o.Tohumlayici.TohumlaAsync(new TohumSecenekleri(ad, parola));

        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Empty(await baglam.Kullanicilar.ToListAsync());
    }

    [Fact]
    public async Task EndToEnd_seededManagerCanLogInWithRealStoreAndHasher()
    {
        var o = await KurAsync();
        await o.Tohumlayici.TohumlaAsync(new TohumSecenekleri("yonetici", "UzunBirParola1"));
        var servis = new GirisServisi(new EfKullaniciDeposu(o.Fabrika), o.Ozetleyici);

        var dogru = await servis.GirisYapAsync("Yonetici", "UzunBirParola1");
        var yanlis = await servis.GirisYapAsync("yonetici", "YanlisParola1");

        Assert.True(dogru.Basarili);
        Assert.Equal(Rol.Yonetici, dogru.Oturum!.Rol);
        Assert.False(yanlis.Basarili);
        Assert.Equal(GirisServisi.GenelHataMesaji, yanlis.Mesaj);
    }
}
