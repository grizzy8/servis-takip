using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Cihazlar;
using ServisTakip.Infrastructure.IsEmirleri;
using ServisTakip.Infrastructure.Musteriler;
using ServisTakip.Infrastructure.Persistence;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Persistence;

/// <summary>I1/I5/I6 gercek PostgreSQL uzerinde: sequence numarasi, eszamanli acilis, garanti sorgusu.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class IsEmriAcmaVeritabaniTests(PostgresFixture db)
{
    private static readonly Oturum Yonetici = new(1, "admin", "Admin", Rol.Yonetici);

    private sealed class Ortam
    {
        public required IDbContextFactory<ServisTakipDbContext> Fabrika { get; init; }
        public required IsEmriAcmaServisi Servis { get; init; }
        public required EfIsEmriDeposu Depo { get; init; }
        public required SabitZaman Zaman { get; init; }
        public int CihazId { get; set; }
        public int KullaniciId { get; set; }
    }

    private async Task<Ortam> KurAsync()
    {
        var baglanti = await db.YeniVeritabaniOlusturAsync();
        var provider = new ServiceCollection().AddServisTakipVeriErisimi(baglanti).BuildServiceProvider();
        var fabrika = provider.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();
        var zaman = new SabitZaman(new DateTime(2026, 6, 15, 9, 0, 0, DateTimeKind.Utc));
        var depo = new EfIsEmriDeposu(fabrika);
        var musteriDeposu = new EfMusteriDeposu(fabrika);
        var cihazDeposu = new EfCihazDeposu(fabrika);

        var musteri = (await new MusteriServisi(musteriDeposu).EkleAsync("Ali Veli", "5321234567")).Musteri!;
        var cihaz = (await new CihazServisi(cihazDeposu, musteriDeposu).TelefonEkleAsync(musteri.Id, "Apple", "iPhone")).Cihaz!;

        // IsEmri.OlusturanId bir Kullanici'ya FK oldugu icin gercek bir kullanici gerekir.
        await using var baglam = fabrika.CreateDbContext();
        var kullanici = new Kullanici("admin", "hash", "Admin", Rol.Yonetici);
        baglam.Kullanicilar.Add(kullanici);
        await baglam.SaveChangesAsync();

        return new Ortam
        {
            Fabrika = fabrika,
            Depo = depo,
            Zaman = zaman,
            CihazId = cihaz.Id,
            KullaniciId = kullanici.Id,
            Servis = new IsEmriAcmaServisi(depo, cihazDeposu, musteriDeposu, zaman),
        };
    }

    private static IsEmriAcmaIstegi Istek(int cihazId, int? onceki = null) =>
        new(cihazId, "Ekran kırık", true, true, 150m, true, "Kılıf", "Çizik var", onceki);

    private static Oturum Resepsiyon(Ortam o) => new(o.KullaniciId, "admin", "Admin", Rol.Resepsiyon);

    [Fact]
    public async Task Ac_persistsOrderWithSequenceNumberAndFirstHistoryRow()
    {
        var o = await KurAsync();

        var sonuc = await o.Servis.AcAsync(Istek(o.CihazId), Resepsiyon(o));

        await using var baglam = o.Fabrika.CreateDbContext();
        var kayit = await baglam.IsEmirleri.Include(i => i.DurumGecmisi).SingleAsync();
        Assert.Equal("2026-000001", kayit.IsEmriNo);
        Assert.Equal(sonuc.IsEmri.Id, kayit.Id);
        Assert.Equal(IsEmriDurumu.Beklemede, kayit.Durum);
        Assert.Equal("Çizik var", kayit.OnDurum);
        var gecmis = Assert.Single(kayit.DurumGecmisi);
        Assert.Null(gecmis.EskiDurum);
        Assert.Equal(IsEmriDurumu.Beklemede, gecmis.YeniDurum);
    }

    [Fact]
    public async Task Ac_consecutiveOrders_getIncreasingNumbers()
    {
        var o = await KurAsync();

        var a = await o.Servis.AcAsync(Istek(o.CihazId), Resepsiyon(o));
        var b = await o.Servis.AcAsync(Istek(o.CihazId), Resepsiyon(o));

        Assert.Equal("2026-000001", a.IsEmri.IsEmriNo);
        Assert.Equal("2026-000002", b.IsEmri.IsEmriNo);
    }

    [Fact]
    public async Task Ac_manyConcurrentOrders_allGetUniqueNumbers()
    {
        var o = await KurAsync();

        var sonuclar = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => Task.Run(() => o.Servis.AcAsync(Istek(o.CihazId), Resepsiyon(o)))));

        var numaralar = sonuclar.Select(s => s.IsEmri.IsEmriNo).ToList();
        Assert.Equal(20, numaralar.Distinct().Count());
        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Equal(20, await baglam.IsEmirleri.CountAsync());
    }

    [Fact]
    public async Task Ac_afterTurkeyNewYear_usesNewYearPrefixButContinuesCounter()
    {
        var o = await KurAsync();
        await o.Servis.AcAsync(Istek(o.CihazId), Resepsiyon(o));
        o.Zaman.Simdi = new DateTime(2026, 12, 31, 21, 0, 0, DateTimeKind.Utc);

        var yeni = await o.Servis.AcAsync(Istek(o.CihazId), Resepsiyon(o));

        Assert.Equal("2027-000002", yeni.IsEmri.IsEmriNo);
    }

    [Fact]
    public async Task OncekiniDegerlendir_readsPartAndServiceWarrantyFromDatabase()
    {
        var o = await KurAsync();
        var onceki = await o.Servis.AcAsync(Istek(o.CihazId), Resepsiyon(o));
        var acilis = o.Zaman.Simdi;
        var teslim = acilis.AddDays(2);

        await using (var baglam = o.Fabrika.CreateDbContext())
        {
            var ie = await baglam.IsEmirleri.SingleAsync(i => i.Id == onceki.IsEmri.Id);
            var parca = new Parca("Ekran Paneli", "Ekran", 1000m, 2, 90);
            var hizmet = new HizmetKalemi("Montaj", 200m, 0);
            baglam.AddRange(parca, hizmet);
            await baglam.SaveChangesAsync();

            baglam.Add(KullanilanParca.Ekle(ie, parca, 1, acilis.AddHours(1)));
            baglam.Add(IsEmriHizmeti.Ekle(ie, hizmet, acilis.AddHours(1)));
            await baglam.SaveChangesAsync();

            ie.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, o.KullaniciId, teslim, "test", IsEmriSonucu.Onarildi, 0m);
            await baglam.SaveChangesAsync();
        }

        o.Zaman.Simdi = teslim.AddDays(10);
        var garanti = await o.Servis.OncekiniDegerlendirAsync(o.CihazId, onceki.IsEmri.Id);

        Assert.True(garanti.Gosterilir);
        Assert.True(garanti.Kapsamda);
        Assert.Equal(teslim.AddDays(90), garanti.Satirlar.Single(s => s.Ad == "Ekran Paneli").Bitis);
        Assert.Null(garanti.Satirlar.Single(s => s.Ad == "Montaj").Bitis);

        // Yeni is emri onceki ile baglanir ve FK kisiti bunu kabul eder.
        o.Zaman.Simdi = teslim.AddDays(10);
        var yeni = await o.Servis.AcAsync(Istek(o.CihazId, onceki.IsEmri.Id), Resepsiyon(o));
        Assert.Equal(onceki.IsEmri.Id, yeni.IsEmri.OncekiIsEmriId);
    }

    [Fact]
    public async Task OncekiniDegerlendir_legacyHugeWarrantyInDatabase_isARuleErrorNotAnUnhandledArgumentError()
    {
        var o = await KurAsync();
        var onceki = await o.Servis.AcAsync(Istek(o.CihazId), Resepsiyon(o));
        var acilis = o.Zaman.Simdi;

        await using (var baglam = o.Fabrika.CreateDbContext())
        {
            var ie = await baglam.IsEmirleri.SingleAsync(i => i.Id == onceki.IsEmri.Id);
            var parca = new Parca("Ekran Paneli", "Ekran", 1000m, 2, 90);
            baglam.Add(parca);
            await baglam.SaveChangesAsync();
            baglam.Add(KullanilanParca.Ekle(ie, parca, 1, acilis.AddHours(1)));
            await baglam.SaveChangesAsync();
            ie.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, o.KullaniciId, acilis.AddDays(2), "test", IsEmriSonucu.Onarildi, 0m);
            await baglam.SaveChangesAsync();

            // Sınır getirilmeden önce yazılmış bozuk veri: domain bunu artık üretemez, doğrudan SQL ile yazılır.
            await baglam.KullanilanParcalar.ExecuteUpdateAsync(s => s.SetProperty(k => k.GarantiGun, 9999999));
        }

        o.Zaman.Simdi = acilis.AddDays(12);
        var hata = await Record.ExceptionAsync(() => o.Servis.OncekiniDegerlendirAsync(o.CihazId, onceki.IsEmri.Id));

        Assert.IsType<DomainKuraliException>(hata);
        Assert.Contains("en çok 3650 gün", hata.Message);
    }

    [Fact]
    public async Task OncekiniDegerlendir_afterWarrantyEnds_isNotCovered()
    {
        var o = await KurAsync();
        var onceki = await o.Servis.AcAsync(Istek(o.CihazId), Resepsiyon(o));
        var teslim = o.Zaman.Simdi.AddDays(1);
        await using (var baglam = o.Fabrika.CreateDbContext())
        {
            var ie = await baglam.IsEmirleri.SingleAsync();
            var parca = new Parca("Batarya", "Batarya", 500m, 2, 30);
            baglam.Add(parca);
            await baglam.SaveChangesAsync();
            baglam.Add(KullanilanParca.Ekle(ie, parca, 1, o.Zaman.Simdi.AddHours(1)));
            await baglam.SaveChangesAsync();
            ie.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, o.KullaniciId, teslim, "test", IsEmriSonucu.Onarildi, 0m);
            await baglam.SaveChangesAsync();
        }

        o.Zaman.Simdi = teslim.AddDays(31);
        var garanti = await o.Servis.OncekiniDegerlendirAsync(o.CihazId, onceki.IsEmri.Id);

        Assert.True(garanti.Gosterilir);
        Assert.False(garanti.Kapsamda);
    }
}
