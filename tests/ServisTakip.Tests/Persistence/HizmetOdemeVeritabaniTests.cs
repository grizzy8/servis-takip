using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Hesaplama;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Cihazlar;
using ServisTakip.Infrastructure.IsEmirleri;
using ServisTakip.Infrastructure.Kimlik;
using ServisTakip.Infrastructure.Musteriler;
using ServisTakip.Infrastructure.Persistence;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Persistence;

/// <summary>H2, O3, D4 gercek PostgreSQL uzerinde: hizmet satiri, odeme, iade siniri yarisi, bakiyeyle teslim.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class HizmetOdemeVeritabaniTests(PostgresFixture db)
{
    private sealed class Ortam
    {
        public required IDbContextFactory<ServisTakipDbContext> Fabrika { get; init; }
        public required ParcaKullanimServisi Parca { get; init; }
        public required HizmetKullanimServisi Hizmet { get; init; }
        public required OdemeServisi Odeme { get; init; }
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
            Islem = new IsEmriIslemServisi(calistirici, new EfKullaniciDeposu(fabrika), zaman),
            Acma = new IsEmriAcmaServisi(new EfIsEmriDeposu(fabrika), cihazDeposu, musteriDeposu, zaman),
            CihazId = cihaz.Id,
            YoneticiId = yonetici.Id,
            ResepsiyonId = resepsiyon.Id,
            TeknisyenId = teknisyen.Id,
        };
    }

    [Fact]
    public async Task HizmetEkle_persistsLineWithCatalogSnapshot_andCatalogChangeDoesNotAffectIt()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var hizmetId = await o.HizmetKalemiOlusturAsync(ucret: 300m, garantiGun: 30);

        var satir = await o.Hizmet.HizmetEkleAsync(isEmriId, hizmetId, o.Teknisyen);

        Assert.True(satir.Id > 0);
        await using (var baglam = o.Fabrika.CreateDbContext())
        {
            await baglam.HizmetKalemleri.ExecuteUpdateAsync(s => s.SetProperty(h => h.VarsayilanUcret, 999m).SetProperty(h => h.VarsayilanGarantiGun, 1));
        }

        await using var kontrol = o.Fabrika.CreateDbContext();
        var kayit = await kontrol.IsEmriHizmetleri.SingleAsync();
        Assert.Equal((isEmriId, hizmetId, 300m, 30), (kayit.IsEmriId, kayit.HizmetKalemiId, kayit.Ucret, kayit.GarantiGun));
    }

    [Fact]
    public async Task HizmetUcretiDegistir_andKaldir_persist()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var hizmetId = await o.HizmetKalemiOlusturAsync();
        var satir = await o.Hizmet.HizmetEkleAsync(isEmriId, hizmetId, o.Teknisyen);

        await o.Hizmet.HizmetUcretiDegistirAsync(isEmriId, satir.Id, 275.50m, o.Teknisyen);

        await using (var baglam = o.Fabrika.CreateDbContext())
        {
            Assert.Equal(275.50m, (await baglam.IsEmriHizmetleri.SingleAsync()).Ucret);
        }

        await o.Hizmet.HizmetKaldirAsync(isEmriId, satir.Id, o.Teknisyen);

        await using var son = o.Fabrika.CreateDbContext();
        Assert.Empty(await son.IsEmriHizmetleri.ToListAsync());
    }

    [Fact]
    public async Task HizmetEkle_closedOrder_technicianBlocked_managerWithReasonLeavesAuditRecord()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var hizmetId = await o.HizmetKalemiOlusturAsync();
        await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.Iptal, "test"), o.Yonetici);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Hizmet.HizmetEkleAsync(isEmriId, hizmetId, o.Teknisyen));
        await o.Hizmet.HizmetEkleAsync(isEmriId, hizmetId, o.Yonetici, kilitNedeni: "Unutulan işçilik");

        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Equal("Unutulan işçilik", (await baglam.Set<KapanisKilidiMudahalesi>().SingleAsync()).Neden);
        Assert.Single(await baglam.IsEmriHizmetleri.ToListAsync());
    }

    [Fact]
    public async Task OdemeEkle_persistsPaymentAndNetPaidIsComputedFromRows()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();

        var odeme = await o.Odeme.OdemeEkleAsync(isEmriId, OdemeTuru.Kapora, OdemeYontemi.Kart, 500m, o.Resepsiyon, "slip 1");
        await o.Odeme.OdemeEkleAsync(isEmriId, OdemeTuru.Kapora, OdemeYontemi.Nakit, 800m, o.Resepsiyon);
        await o.Odeme.OdemeEkleAsync(isEmriId, OdemeTuru.Iade, OdemeYontemi.Nakit, 100m, o.Resepsiyon);

        Assert.True(odeme.Id > 0);
        Assert.Equal(1200m, await o.NetOdenenAsync(isEmriId));
    }

    [Fact]
    public async Task OdemeEkle_refundOverNetPaid_isRejectedAndNothingIsWritten()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        await o.Odeme.OdemeEkleAsync(isEmriId, OdemeTuru.Kapora, OdemeYontemi.Nakit, 500m, o.Resepsiyon);

        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Odeme.OdemeEkleAsync(isEmriId, OdemeTuru.Iade, OdemeYontemi.Nakit, 500.01m, o.Resepsiyon));

        Assert.Equal(500m, await o.NetOdenenAsync(isEmriId));
    }

    [Fact]
    public async Task OdemeEkle_concurrentRefunds_neverExceedNetPaid()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        await o.Odeme.OdemeEkleAsync(isEmriId, OdemeTuru.Kapora, OdemeYontemi.Nakit, 1000m, o.Resepsiyon);

        var sonuclar = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Task.Run(async () =>
        {
            try
            {
                await o.Odeme.OdemeEkleAsync(isEmriId, OdemeTuru.Iade, OdemeYontemi.Nakit, 400m, o.Resepsiyon);
                return true;
            }
            catch (DomainKuraliException)
            {
                return false;
            }
        })));

        Assert.Equal(2, sonuclar.Count(s => s));
        Assert.Equal(200m, await o.NetOdenenAsync(isEmriId));
    }

    [Fact]
    public async Task OdemeEkle_concurrentFinalPayments_cannotExceedBalance()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var hizmetId = await o.HizmetKalemiOlusturAsync(ucret: 1000m);
        await o.Hizmet.HizmetEkleAsync(isEmriId, hizmetId, o.Teknisyen);

        var sonuclar = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Task.Run(async () =>
        {
            try
            {
                await o.Odeme.OdemeEkleAsync(isEmriId, OdemeTuru.Nihai, OdemeYontemi.Nakit, 400m, o.Resepsiyon);
                return true;
            }
            catch (DomainKuraliException)
            {
                return false;
            }
        })));

        Assert.Equal(2, sonuclar.Count(s => s));
        Assert.Equal(800m, await o.NetOdenenAsync(isEmriId));
    }

    [Fact]
    public async Task OdemeEkle_closedOrder_stillAcceptsRefundWithoutAuditRecord()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        await o.Odeme.OdemeEkleAsync(isEmriId, OdemeTuru.Kapora, OdemeYontemi.Nakit, 300m, o.Resepsiyon);
        await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.Iptal, "test"), o.Yonetici);

        await o.Odeme.OdemeEkleAsync(isEmriId, OdemeTuru.Iade, OdemeYontemi.Nakit, 300m, o.Resepsiyon);

        Assert.Equal(0m, await o.NetOdenenAsync(isEmriId));
        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Empty(await baglam.Set<KapanisKilidiMudahalesi>().ToListAsync());
    }

    [Fact]
    public async Task ArizaTespiti_enteredByAssignedTechnician_unlocksOnayBekliyorEndToEnd()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.Incelemede), o.Teknisyen);

        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.OnayBekliyor), o.Teknisyen));

        await o.Islem.ArizaTespitiGirAsync(isEmriId, "Batarya şişmiş", 850m, o.Teknisyen);
        var sonuc = await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.OnayBekliyor), o.Teknisyen);

        Assert.Equal(IsEmriDurumu.OnayBekliyor, sonuc.Durum);
        await using var baglam = o.Fabrika.CreateDbContext();
        var kayit = await baglam.IsEmirleri.SingleAsync(i => i.Id == isEmriId);
        Assert.Equal(("Batarya şişmiş", 850m), (kayit.ArizaTespiti, kayit.TahminiUcret));
    }

    [Fact]
    public async Task Iptal_withPartLines_keepsStockDeductedAndWarns()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var parcaId = await o.ParcaOlusturAsync(stok: 3, fiyat: 1000m);
        await o.Parca.ParcaEkleAsync(isEmriId, parcaId, 2, o.Teknisyen);

        var sonuc = await o.Islem.DurumDegistirUyarilarlaAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.Iptal), o.Resepsiyon);

        Assert.Equal(1, await o.StokAsync(parcaId));
        Assert.Contains("1 parça kalemi (2 adet)", Assert.Single(sonuc.Uyarilar));
    }

    [Fact]
    public async Task EndToEnd_partsServiceAndPayments_decideDeliveryByBalance()
    {
        var o = await KurAsync();
        var isEmriId = await o.AtanmisIsEmriAsync();
        var parcaId = await o.ParcaOlusturAsync(stok: 3, fiyat: 1000m);
        var hizmetId = await o.HizmetKalemiOlusturAsync(ucret: 300m);
        await o.Parca.ParcaEkleAsync(isEmriId, parcaId, 1, o.Teknisyen);
        await o.Hizmet.HizmetEkleAsync(isEmriId, hizmetId, o.Teknisyen);
        await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.Hazir, "test"), o.Yonetici);

        // Toplam 1300; 1299 odenince bakiye 1 oldugu icin Resepsiyon teslim edemez.
        await o.Odeme.OdemeEkleAsync(isEmriId, OdemeTuru.Kapora, OdemeYontemi.Nakit, 500m, o.Resepsiyon);
        await o.Odeme.OdemeEkleAsync(isEmriId, OdemeTuru.Nihai, OdemeYontemi.Nakit, 799m, o.Resepsiyon);
        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.TeslimEdildi), o.Resepsiyon));

        await o.Odeme.OdemeEkleAsync(isEmriId, OdemeTuru.Nihai, OdemeYontemi.Nakit, 1m, o.Resepsiyon);
        var sonuc = await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(isEmriId, IsEmriDurumu.TeslimEdildi), o.Resepsiyon);

        Assert.Equal(IsEmriDurumu.TeslimEdildi, sonuc.Durum);
        Assert.Equal(IsEmriSonucu.Onarildi, sonuc.Sonuc);
    }
}
