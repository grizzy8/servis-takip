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
using ServisTakip.Infrastructure.Kimlik;
using ServisTakip.Infrastructure.Musteriler;
using ServisTakip.Infrastructure.Persistence;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Persistence;

/// <summary>P3, P4, B5 gercek PostgreSQL uzerinde: atomik stok, tek transaction, geri alma, eszamanlilik, kapanis kilidi.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class ParcaKullanimVeritabaniTests(PostgresFixture db)
{
    private sealed class Ortam
    {
        public required IDbContextFactory<ServisTakipDbContext> Fabrika { get; init; }
        public required ParcaKullanimServisi Parca { get; init; }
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
            Islem = new IsEmriIslemServisi(calistirici, new EfKullaniciDeposu(fabrika), zaman),
            Acma = new IsEmriAcmaServisi(new EfIsEmriDeposu(fabrika), cihazDeposu, musteriDeposu, zaman),
            CihazId = cihaz.Id,
            YoneticiId = yonetici.Id,
            ResepsiyonId = resepsiyon.Id,
            TeknisyenId = teknisyen.Id,
        };
    }

    [Fact]
    public async Task ParcaEkle_persistsLineWithSnapshotDecrementsStockAndWritesMovement()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var parcaId = await o.ParcaOlusturAsync(stok: 5, fiyat: 1250m, garantiGun: 60);

        var satir = await o.Parca.ParcaEkleAsync(isEmriId, parcaId, 2, o.Teknisyen);

        Assert.True(satir.Id > 0);
        Assert.Equal(3, await o.StokAsync(parcaId));
        await using var baglam = o.Fabrika.CreateDbContext();
        var kayit = await baglam.KullanilanParcalar.SingleAsync();
        Assert.Equal((isEmriId, parcaId, 2, 1250m, 60), (kayit.IsEmriId, kayit.ParcaId, kayit.Adet, kayit.BirimFiyat, kayit.GarantiGun));
        var hareket = await baglam.StokHareketleri.SingleAsync(h => h.Tur == StokHareketTuru.IsEmriKullanim);
        Assert.Equal((-2, isEmriId, o.TeknisyenId), (hareket.Miktar, hareket.IsEmriId, hareket.KullaniciId));
    }

    [Fact]
    public async Task ParcaEkle_laterCatalogPriceChange_doesNotAffectExistingLine()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var parcaId = await o.ParcaOlusturAsync(stok: 5, fiyat: 1000m);
        await o.Parca.ParcaEkleAsync(isEmriId, parcaId, 1, o.Teknisyen);

        await using (var baglam = o.Fabrika.CreateDbContext())
        {
            await baglam.Parcalar.Where(p => p.Id == parcaId).ExecuteUpdateAsync(s => s.SetProperty(p => p.BirimFiyat, 2000m));
        }

        await using var kontrol = o.Fabrika.CreateDbContext();
        Assert.Equal(1000m, (await kontrol.KullanilanParcalar.SingleAsync()).BirimFiyat);
    }

    [Fact]
    public async Task ParcaEkle_insufficientStock_rollsBackEverything()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var parcaId = await o.ParcaOlusturAsync(stok: 1);

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Parca.ParcaEkleAsync(isEmriId, parcaId, 2, o.Teknisyen));

        Assert.Contains("Stok yetersiz", hata.Message);
        Assert.Equal(1, await o.StokAsync(parcaId));
        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Empty(await baglam.KullanilanParcalar.ToListAsync());
        Assert.Equal(0, await o.HareketSayisiAsync(parcaId, StokHareketTuru.IsEmriKullanim));
    }

    [Fact]
    public async Task ParcaEkle_manyConcurrentOrdersForLimitedStock_neverOversellsAndNeverGoesNegative()
    {
        var o = await KurAsync();
        var parcaId = await o.ParcaOlusturAsync(stok: 4);
        var isEmirleri = new List<int>();
        for (var i = 0; i < 10; i++)
        {
            isEmirleri.Add(await o.AtanmisIsEmriAsync());
        }

        var sonuclar = await Task.WhenAll(isEmirleri.Select(id => Task.Run(async () =>
        {
            try
            {
                await o.Parca.ParcaEkleAsync(id, parcaId, 1, o.Teknisyen);
                return true;
            }
            catch (DomainKuraliException)
            {
                return false;
            }
        })));

        Assert.Equal(4, sonuclar.Count(s => s));
        Assert.Equal(0, await o.StokAsync(parcaId));
        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Equal(4, await baglam.KullanilanParcalar.CountAsync());
        Assert.Equal(4, await o.HareketSayisiAsync(parcaId, StokHareketTuru.IsEmriKullanim));
    }

    [Fact]
    public async Task ParcaKaldir_returnsStockWritesReversalAndRemovesLine()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var parcaId = await o.ParcaOlusturAsync(stok: 5);
        var satir = await o.Parca.ParcaEkleAsync(isEmriId, parcaId, 3, o.Teknisyen);
        Assert.Equal(2, await o.StokAsync(parcaId));

        await o.Parca.ParcaKaldirAsync(isEmriId, satir.Id, o.Teknisyen);

        Assert.Equal(5, await o.StokAsync(parcaId));
        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Empty(await baglam.KullanilanParcalar.ToListAsync());
        Assert.Equal(1, await o.HareketSayisiAsync(parcaId, StokHareketTuru.IsEmriGeriAlma));
        // Stok toplami hareket toplamiyla tutarli: giris 5, kullanim -3, geri alma +3.
        Assert.Equal(5, await baglam.StokHareketleri.Where(h => h.ParcaId == parcaId).SumAsync(h => h.Miktar));
    }

    [Fact]
    public async Task ParcaEkle_closedOrder_technicianBlocked_managerWithReasonSucceedsAndAuditIsStored()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var parcaId = await o.ParcaOlusturAsync(stok: 5);
        await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.Iptal, "test"), o.Yonetici);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Parca.ParcaEkleAsync(isEmriId, parcaId, 1, o.Teknisyen));
        Assert.Equal(5, await o.StokAsync(parcaId));

        await o.Parca.ParcaEkleAsync(isEmriId, parcaId, 1, o.Yonetici, kilitNedeni: "Müşteri ek parça istedi");

        Assert.Equal(4, await o.StokAsync(parcaId));
        await using var baglam = o.Fabrika.CreateDbContext();
        var mudahale = await baglam.Set<KapanisKilidiMudahalesi>().SingleAsync();
        Assert.Equal("Müşteri ek parça istedi", mudahale.Neden);
        Assert.Equal(o.YoneticiId, mudahale.KullaniciId);
    }

    [Fact]
    public async Task ParcaEkle_closedOrderWithInsufficientStock_leavesNoAuditRecord()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var parcaId = await o.ParcaOlusturAsync(stok: 0);
        await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.Iptal, "test"), o.Yonetici);

        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Parca.ParcaEkleAsync(isEmriId, parcaId, 1, o.Yonetici, kilitNedeni: "deneme"));

        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Empty(await baglam.Set<KapanisKilidiMudahalesi>().ToListAsync());
    }

    [Fact]
    public async Task ParcaEkle_bakiyeIncludesNewLine_forTheDeliveryCheck()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var parcaId = await o.ParcaOlusturAsync(stok: 5, fiyat: 700m);
        await o.Parca.ParcaEkleAsync(isEmriId, parcaId, 1, o.Teknisyen);
        await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.Hazir, "test"), o.Yonetici);

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.TeslimEdildi), o.Resepsiyon));

        Assert.Contains("Kalan bakiye ödenmeden", hata.Message);
    }
}
