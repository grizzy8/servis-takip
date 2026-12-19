using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Hesaplama;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Cihazlar;
using ServisTakip.Infrastructure.IsEmirleri;
using ServisTakip.Infrastructure.Kimlik;
using ServisTakip.Infrastructure.Musteriler;
using ServisTakip.Infrastructure.Depolar;
using ServisTakip.Infrastructure.Persistence;
using ServisTakip.Infrastructure.Yonetim;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Persistence;

/// <summary>K3, M4, C4, P2 gercek PostgreSQL uzerinde: kullanici/musteri/cihaz pasiflestirme kurallari, katalog ve stok islemleri.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class YonetimVeritabaniTests(PostgresFixture db)
{
    private sealed class Ortam
    {
        public required IDbContextFactory<ServisTakipDbContext> Fabrika { get; init; }
        public required ParcaKullanimServisi Parca { get; init; }
        public required HizmetKullanimServisi Hizmet { get; init; }
        public required OdemeServisi Odeme { get; init; }
        public required KullaniciYonetimServisi Kullanicilar { get; init; }
        public required KayitDurumServisi Kayitlar { get; init; }
        public required KatalogServisi Katalog { get; init; }
        public required int MusteriId { get; init; }
        public required IsEmriIslemServisi Islem { get; init; }
        public required IsEmriAcmaServisi Acma { get; init; }
        public required int CihazId { get; init; }
        public required int YoneticiId { get; init; }
        public required int ResepsiyonId { get; init; }
        public required int TeknisyenId { get; init; }

        public Oturum Resepsiyon => new(ResepsiyonId, "resp", "R", Rol.Resepsiyon);
        public Oturum Yonetici => new(YoneticiId, "admin", "A", Rol.Yonetici);
        public Oturum Teknisyen => new(TeknisyenId, "tek", "T", Rol.Teknisyen);

        public async Task<int> AtanmisIsEmriAsync()
        {
            var id = (await Acma.AcAsync(new IsEmriAcmaIstegi(CihazId, "Ekran", true, true, 0m, false), Resepsiyon)).IsEmri.Id;
            await Islem.TeknisyenAtaAsync(id, TeknisyenId, Resepsiyon);
            return id;
        }

        public async Task<int> ParcaOlusturAsync(int stok, decimal fiyat = 1000m, int garantiGun = 90)
        {
            await using var baglam = Fabrika.CreateDbContext();
            var parca = new Parca("Ekran Paneli", "Ekran", fiyat, 2, garantiGun);
            baglam.Add(parca);
            await baglam.SaveChangesAsync();
            if (stok > 0)
            {
                baglam.Add(parca.StokGirisiYap(stok, YoneticiId, DateTime.UtcNow));
                await baglam.SaveChangesAsync();
            }

            return parca.Id;
        }

        public async Task<int> HizmetKalemiOlusturAsync(decimal ucret = 300m, int garantiGun = 30)
        {
            await using var baglam = Fabrika.CreateDbContext();
            var hizmet = new HizmetKalemi("Ekran işçiliği", ucret, garantiGun);
            baglam.Add(hizmet);
            await baglam.SaveChangesAsync();
            return hizmet.Id;
        }

        public async Task<decimal> NetOdenenAsync(int isEmriId)
        {
            await using var baglam = Fabrika.CreateDbContext();
            return Ucretlendirme.NetOdenen(await baglam.Odemeler.Where(o => o.IsEmriId == isEmriId).ToListAsync());
        }

        public async Task<int> StokAsync(int parcaId)
        {
            await using var baglam = Fabrika.CreateDbContext();
            return (await baglam.Parcalar.AsNoTracking().SingleAsync(p => p.Id == parcaId)).StokMiktari;
        }

        public async Task<int> HareketSayisiAsync(int parcaId, StokHareketTuru tur)
        {
            await using var baglam = Fabrika.CreateDbContext();
            return await baglam.StokHareketleri.CountAsync(h => h.ParcaId == parcaId && h.Tur == tur);
        }
    }

    private sealed class SahteOzetleyiciDb : IParolaOzetleyici
    {
        public string Ozetle(string parola) => "H:" + parola;
        public bool Dogrula(string parola, string ozet) => ozet == "H:" + parola;
    }

    private async Task<Ortam> KurAsync()
    {
        var baglanti = await db.YeniVeritabaniOlusturAsync();
        var provider = new ServiceCollection().AddServisTakipVeriErisimi(baglanti).BuildServiceProvider();
        var fabrika = provider.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();
        var zaman = new SabitZaman(new DateTime(2026, 6, 15, 9, 0, 0, DateTimeKind.Utc));
        var musteriDeposu = new EfMusteriDeposu(fabrika);
        var cihazDeposu = new EfCihazDeposu(fabrika);

        var musteri = (await new MusteriServisi(musteriDeposu).EkleAsync("Ali Veli", "5321234567")).Musteri!;
        var cihaz = (await new CihazServisi(cihazDeposu, musteriDeposu).TelefonEkleAsync(musteri.Id, "Apple", "iPhone")).Cihaz!;

        var yonetici = new Kullanici("admin", "h", "Admin", Rol.Yonetici);
        var resepsiyon = new Kullanici("resp", "h", "Resp", Rol.Resepsiyon);
        var teknisyen = new Kullanici("tek", "h", "Tek", Rol.Teknisyen);
        await using (var baglam = fabrika.CreateDbContext())
        {
            baglam.Kullanicilar.AddRange(yonetici, resepsiyon, teknisyen);
            await baglam.SaveChangesAsync();
        }

        var calistirici = new EfKilitliIsEmriCalistirici(fabrika);
        return new Ortam
        {
            Fabrika = fabrika,
            Parca = new ParcaKullanimServisi(calistirici, zaman),
            Hizmet = new HizmetKullanimServisi(calistirici, zaman),
            Odeme = new OdemeServisi(calistirici, zaman),
            Kullanicilar = new KullaniciYonetimServisi(new EfKullaniciYonetimDeposu(fabrika), new EfAcikIsEmriSorgusu(fabrika), new SahteOzetleyiciDb()),
            Kayitlar = new KayitDurumServisi(musteriDeposu, cihazDeposu, new EfAcikIsEmriSorgusu(fabrika)),
            Katalog = new KatalogServisi(new EfParcaDeposu(fabrika), new EfRepository<HizmetKalemi>(fabrika), new EfRepository<KategoriParcaEslemesi>(fabrika), zaman),
            MusteriId = musteri.Id,
            Islem = new IsEmriIslemServisi(calistirici, new EfKullaniciDeposu(fabrika), zaman),
            Acma = new IsEmriAcmaServisi(new EfIsEmriDeposu(fabrika), cihazDeposu, musteriDeposu, zaman),
            CihazId = cihaz.Id,
            YoneticiId = yonetici.Id,
            ResepsiyonId = resepsiyon.Id,
            TeknisyenId = teknisyen.Id,
        };
    }

    private async Task<int> IkinciTeknisyenAsync(Ortam o)
    {
        await using var baglam = o.Fabrika.CreateDbContext();
        var k = new Kullanici("tek2", "h", "Tek2", Rol.Teknisyen);
        baglam.Add(k);
        await baglam.SaveChangesAsync();
        return k.Id;
    }

    private static Task KapatVeTeslimEtAsync(Ortam o, int isEmriId) => KapatVeTeslimEtCoreAsync(o, isEmriId);

    private static async Task KapatVeTeslimEtCoreAsync(Ortam o, int isEmriId)
    {
        await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.Iptal, "test"), o.Yonetici);
        await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.TeslimEdildi), o.Resepsiyon);
    }

    [Fact]
    public async Task TeknisyenPasiflestir_openOrderBlocks_reassignOrDeliveryUnblocks()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Kullanicilar.PasiflestirAsync(o.TeknisyenId, o.Yonetici));
        Assert.Contains("1 açık iş emri", hata.Message);

        var ikinci = await IkinciTeknisyenAsync(o);
        await o.Islem.TeknisyenAtaAsync(isEmriId, ikinci, o.Resepsiyon);
        await o.Kullanicilar.PasiflestirAsync(o.TeknisyenId, o.Yonetici);

        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.False((await baglam.Kullanicilar.SingleAsync(k => k.Id == o.TeknisyenId)).Aktif);
    }

    [Fact]
    public async Task TeknisyenPasiflestir_afterDelivery_isAllowed_andClosedOrderIsNotOpen()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        await KapatVeTeslimEtAsync(o, isEmriId);

        await o.Kullanicilar.PasiflestirAsync(o.TeknisyenId, o.Yonetici);

        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.False((await baglam.Kullanicilar.SingleAsync(k => k.Id == o.TeknisyenId)).Aktif);
    }

    [Fact]
    public async Task IptalDurumundakiIsEmri_stillCountsAsOpen()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.Iptal, "test"), o.Yonetici);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Kayitlar.CihazPasiflestirAsync(o.CihazId, o.Resepsiyon));
    }

    [Fact]
    public async Task MusteriVeCihazPasiflestir_openOrderBlocks_thenAllowedAfterDelivery_andNewOrderIsRefused()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Kayitlar.MusteriPasiflestirAsync(o.MusteriId, o.Resepsiyon));
        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Kayitlar.CihazPasiflestirAsync(o.CihazId, o.Resepsiyon));

        await KapatVeTeslimEtAsync(o, isEmriId);
        await o.Kayitlar.CihazPasiflestirAsync(o.CihazId, o.Resepsiyon);
        await o.Kayitlar.MusteriPasiflestirAsync(o.MusteriId, o.Resepsiyon);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.AtanmisIsEmriAsync());
        await o.Kayitlar.MusteriAktiflestirAsync(o.MusteriId, o.Yonetici);
        await o.Kayitlar.CihazAktiflestirAsync(o.CihazId, o.Yonetici);
        Assert.True(await o.AtanmisIsEmriAsync() > 0);
    }

    [Fact]
    public async Task KullaniciEkle_persists_andDuplicateNameIsRejectedCaseInsensitively()
    {
        var o = await KurAsync();

        var k = await o.Kullanicilar.EkleAsync("Yeni.Kisi", "uzunparola1", "Yeni Kişi", Rol.Teknisyen, o.Yonetici);

        Assert.True(k.Id > 0);
        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Kullanicilar.EkleAsync("YENI.KISI", "uzunparola1", "Başka", Rol.Resepsiyon, o.Yonetici));
        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Equal(1, await baglam.Kullanicilar.CountAsync(x => x.KullaniciAdi == "yeni.kisi"));
    }

    [Fact]
    public async Task LastActiveManager_cannotBeDemotedOrDeactivated_realCount()
    {
        var o = await KurAsync();

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Kullanicilar.RolDegistirAsync(o.YoneticiId, Rol.Resepsiyon, o.Yonetici));
        var ikinci = await o.Kullanicilar.EkleAsync("admin2", "uzunparola1", "Admin 2", Rol.Yonetici, o.Yonetici);
        await o.Kullanicilar.PasiflestirAsync(o.YoneticiId, new Oturum(ikinci.Id, "admin2", "A2", Rol.Yonetici));

        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Kullanicilar.PasiflestirAsync(ikinci.Id, new Oturum(999, "x", "x", Rol.Yonetici)));
    }

    [Fact]
    public async Task StokGirisi_andCorrection_writeMovementsAndRespectZeroFloor()
    {
        var o = await KurAsync();
        var parca = await o.Katalog.ParcaEkleAsync("Batarya", "Batarya", 400m, 3, 30, o.Yonetici);

        await o.Katalog.StokGirisiAsync(parca.Id, 5, o.Yonetici, "Tedarikçi");
        await o.Katalog.StokDuzeltmesiAsync(parca.Id, -2, o.Yonetici, "Sayım");
        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Katalog.StokDuzeltmesiAsync(parca.Id, -4, o.Yonetici));

        Assert.Equal(3, await o.StokAsync(parca.Id));
        Assert.Equal(1, await o.HareketSayisiAsync(parca.Id, StokHareketTuru.Giris));
        Assert.Equal(1, await o.HareketSayisiAsync(parca.Id, StokHareketTuru.Duzeltme));
    }

    [Fact]
    public async Task StokGirisi_concurrentWithOrderConsumption_losesNoUpdate()
    {
        var o = await KurAsync();
        var parcaId = await o.ParcaOlusturAsync(stok: 20);
        var isEmirleri = new List<int>();
        for (var i = 0; i < 10; i++) { isEmirleri.Add(await o.AtanmisIsEmriAsync()); }

        var girisler = Enumerable.Range(0, 10).Select(_ => Task.Run(() => o.Katalog.StokGirisiAsync(parcaId, 1, o.Yonetici)));
        var cikislar = isEmirleri.Select(id => Task.Run(() => o.Parca.ParcaEkleAsync(id, parcaId, 1, o.Teknisyen)));
        await Task.WhenAll(girisler.Cast<Task>().Concat(cikislar));

        Assert.Equal(20, await o.StokAsync(parcaId));
        Assert.Equal(10, await o.HareketSayisiAsync(parcaId, StokHareketTuru.Giris) - 1);
    }

    [Fact]
    public async Task KritikStoktakiler_realQuery_listsActiveAtOrBelowThresholdOrderedByName()
    {
        var o = await KurAsync();
        var az = await o.Katalog.ParcaEkleAsync("Az", "Ekran", 1m, 5, 30, o.Yonetici);
        var esit = await o.Katalog.ParcaEkleAsync("Eşit", "Ekran", 1m, 5, 30, o.Yonetici);
        var cok = await o.Katalog.ParcaEkleAsync("Çok", "Ekran", 1m, 5, 30, o.Yonetici);
        var pasif = await o.Katalog.ParcaEkleAsync("Pasif", "Ekran", 1m, 5, 30, o.Yonetici);
        await o.Katalog.StokGirisiAsync(az.Id, 4, o.Yonetici);
        await o.Katalog.StokGirisiAsync(esit.Id, 5, o.Yonetici);
        await o.Katalog.StokGirisiAsync(cok.Id, 6, o.Yonetici);
        await o.Katalog.ParcaPasiflestirAsync(pasif.Id, o.Yonetici);

        var liste = await o.Katalog.KritikStoktakilerAsync(o.Yonetici);

        Assert.Equal([az.Id, esit.Id], liste.Select(p => p.Id));
    }

    [Fact]
    public async Task ParcaPasiflestir_blocksNewUseButKeepsExistingLine()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var parcaId = await o.ParcaOlusturAsync(stok: 5);
        await o.Parca.ParcaEkleAsync(isEmriId, parcaId, 1, o.Teknisyen);

        await o.Katalog.ParcaPasiflestirAsync(parcaId, o.Yonetici);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Parca.ParcaEkleAsync(isEmriId, parcaId, 1, o.Teknisyen));
        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Single(await baglam.KullanilanParcalar.ToListAsync());
    }

    [Fact]
    public async Task HizmetPasiflestir_blocksNewUseButKeepsExistingLine()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var hizmet = await o.Katalog.HizmetEkleAsync("İşçilik", 200m, 30, o.Yonetici);
        await o.Hizmet.HizmetEkleAsync(isEmriId, hizmet.Id, o.Teknisyen);

        await o.Katalog.HizmetPasiflestirAsync(hizmet.Id, o.Yonetici);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Hizmet.HizmetEkleAsync(isEmriId, hizmet.Id, o.Teknisyen));
        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Single(await baglam.IsEmriHizmetleri.ToListAsync());
    }
}
