using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Ai;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Cihazlar;
using ServisTakip.Infrastructure.Depolar;
using ServisTakip.Infrastructure.IsEmirleri;
using ServisTakip.Infrastructure.Musteriler;
using ServisTakip.Infrastructure.Persistence;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.Musteriler;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Persistence;

/// <summary>D5 gerçek PostgreSQL üzerinde: öneri ve onaylı kategori iş emri satırına yazılır, CHECK kısıtı ihlal edilmez.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class AiOneriVeritabaniTests(PostgresFixture db)
{
    private sealed class SahteAi(string cevap) : IAiService
    {
        public bool Hata { get; set; }

        public bool Etkin => true;

        public Task<string> JsonUretAsync(AiIstegi istek, CancellationToken ct = default) =>
            Hata ? Task.FromException<string>(new AiHatasi("kapali")) : Task.FromResult(cevap);
    }

    private async Task<(IDbContextFactory<ServisTakipDbContext> Fabrika, AiOneriServisi Servis, SahteAi Ai, int IsEmriId, Oturum Resepsiyon, int EkranId, int BataryaId)> KurAsync(string cevap)
    {
        var baglanti = await db.YeniVeritabaniOlusturAsync();
        var provider = new ServiceCollection().AddServisTakipVeriErisimi(baglanti).BuildServiceProvider();
        var fabrika = provider.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();
        var zaman = new SabitZaman(new DateTime(2026, 6, 15, 9, 0, 0, DateTimeKind.Utc));
        var musteriDeposu = new EfMusteriDeposu(fabrika);
        var cihazDeposu = new EfCihazDeposu(fabrika);

        var musteri = (await new MusteriServisi(musteriDeposu).EkleAsync("Ali Veli", "5321234567")).Musteri!;
        var cihaz = (await new CihazServisi(cihazDeposu, musteriDeposu).TelefonEkleAsync(musteri.Id, "Apple", "iPhone")).Cihaz!;
        var resepsiyon = new Kullanici("resp", "h", "Resp", Rol.Resepsiyon);
        var ekran = new ArizaKategorisi("Ekran", 2);
        var batarya = new ArizaKategorisi("Batarya", 3);
        await using (var baglam = fabrika.CreateDbContext())
        {
            baglam.Kullanicilar.Add(resepsiyon);
            baglam.ArizaKategorileri.AddRange(ekran, batarya);
            await baglam.SaveChangesAsync();
        }

        var oturum = new Oturum(resepsiyon.Id, "resp", "R", Rol.Resepsiyon);
        var isEmri = (await new IsEmriAcmaServisi(new EfIsEmriDeposu(fabrika), cihazDeposu, musteriDeposu, zaman)
            .AcAsync(new IsEmriAcmaIstegi(cihaz.Id, "Ekran kirik, 0532 123 45 67 arayin", true, true, 0m, false), oturum)).IsEmri;

        var ai = new SahteAi(cevap);
        var servis = new AiOneriServisi(
            new ArizaSiniflandirmaServisi(ai),
            new EfRepository<ArizaKategorisi>(fabrika),
            new EfKilitliIsEmriCalistirici(fabrika));
        return (fabrika, servis, ai, isEmri.Id, oturum, ekran.Id, batarya.Id);
    }

    private static async Task<IsEmri> OkuAsync(IDbContextFactory<ServisTakipDbContext> fabrika, int id)
    {
        await using var baglam = fabrika.CreateDbContext();
        return await baglam.IsEmirleri.AsNoTracking().SingleAsync(i => i.Id == id);
    }

    [Fact]
    public async Task OneriAl_andOnayla_persistFirstSuggestionAndApprovedCategorySeparately()
    {
        var k = await KurAsync("""{"kategori":"Ekran"}""");

        var oneri = await k.Servis.OneriAlAsync(k.IsEmriId, k.Resepsiyon);
        await k.Servis.KategoriOnaylaAsync(k.IsEmriId, k.BataryaId, k.Resepsiyon);

        Assert.Equal(AiSonucDurumu.Onerildi, oneri.Durum);
        var kayit = await OkuAsync(k.Fabrika, k.IsEmriId);
        Assert.Equal(AiSonucDurumu.Onerildi, kayit.AiSonucDurumu);
        Assert.Equal(k.EkranId, kayit.AiOnerilenKategoriId);
        Assert.Equal(k.BataryaId, kayit.OnayliKategoriId);
    }

    [Fact]
    public async Task OneriAl_providerDown_persistsKapaliWithoutCategory_andRetryFillsIt()
    {
        var k = await KurAsync("""{"kategori":"Batarya"}""");
        k.Ai.Hata = true;

        await k.Servis.OneriAlAsync(k.IsEmriId, k.Resepsiyon);

        var once = await OkuAsync(k.Fabrika, k.IsEmriId);
        Assert.Equal(AiSonucDurumu.Kapali, once.AiSonucDurumu);
        Assert.Null(once.AiOnerilenKategoriId);

        k.Ai.Hata = false;
        await k.Servis.OneriAlAsync(k.IsEmriId, k.Resepsiyon);

        var sonra = await OkuAsync(k.Fabrika, k.IsEmriId);
        Assert.Equal(AiSonucDurumu.Onerildi, sonra.AiSonucDurumu);
        Assert.Equal(k.BataryaId, sonra.AiOnerilenKategoriId);
    }

    [Fact]
    public async Task OneriAl_invalidModelOutput_persistsNoCategory()
    {
        var k = await KurAsync("""{"kategori":"Anakart"}""");

        var sonuc = await k.Servis.OneriAlAsync(k.IsEmriId, k.Resepsiyon);

        Assert.Equal(AiSonucDurumu.Kapali, sonuc.Durum);
        var kayit = await OkuAsync(k.Fabrika, k.IsEmriId);
        Assert.Null(kayit.AiOnerilenKategoriId);
    }
}
