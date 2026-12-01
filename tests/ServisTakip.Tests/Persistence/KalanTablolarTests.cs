using Microsoft.EntityFrameworkCore;
using Npgsql;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Hesaplama;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.Persistence.PostgresFixtureExtensions;

namespace ServisTakip.Tests.Persistence;

/// <summary>Parça, stok, hizmet, ödeme ve eşleme tablolarının kısıtları ve uçtan uca hesap (gerçek PostgreSQL).</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class KalanTablolarTests(PostgresFixture db)
{
    private const string CheckIhlali = "23514";
    private const string BenzersizIhlali = "23505";
    private const string YabanciAnahtarIhlali = "23503";

    private static async Task<string?> HataKodu(Func<Task> islem)
    {
        try
        {
            await islem();
            return null;
        }
        catch (Exception hata)
        {
            for (var e = hata; e is not null; e = e.InnerException)
            {
                if (e is PostgresException pg)
                {
                    return pg.SqlState;
                }
            }

            throw;
        }
    }

    [Fact]
    public async Task Parca_negativeStock_isRejectedByCheck()
    {
        var parca = await db.ParcaOlusturAsync();

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"UPDATE \"Parca\" SET \"StokMiktari\" = -1 WHERE \"Id\" = {parca.Id}"));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task Parca_concurrentCardEdits_areRejectedByRowVersion()
    {
        var parca = await db.ParcaOlusturAsync();

        await using var a = db.YeniBaglam();
        await using var b = db.YeniBaglam();
        var birinci = await a.Parcalar.SingleAsync(p => p.Id == parca.Id);
        var ikinci = await b.Parcalar.SingleAsync(p => p.Id == parca.Id);

        birinci.KartBilgisiGuncelle("A", "Ekran", null, 100m, 1, 0);
        await a.SaveChangesAsync();

        ikinci.KartBilgisiGuncelle("B", "Ekran", null, 200m, 1, 0);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
    }

    [Fact]
    public async Task StokGirisi_savedTogetherWithMovement_updatesStockAndKeepsHistory()
    {
        var t = await db.TohumOlusturAsync();
        var parca = await db.ParcaOlusturAsync();

        await using (var baglam = db.YeniBaglam())
        {
            var yuklu = await baglam.Parcalar.SingleAsync(p => p.Id == parca.Id);
            baglam.StokHareketleri.Add(yuklu.StokGirisiYap(10, t.KullaniciId, Simdi, "İlk giriş"));
            await baglam.SaveChangesAsync();
        }

        await using var kontrol = db.YeniBaglam();
        Assert.Equal(10, (await kontrol.Parcalar.SingleAsync(p => p.Id == parca.Id)).StokMiktari);
        var hareket = await kontrol.StokHareketleri.SingleAsync(h => h.ParcaId == parca.Id);
        Assert.Equal(StokHareketTuru.Giris, hareket.Tur);
        Assert.Equal(10, hareket.Miktar);
    }

    [Fact]
    public async Task AtomicStockDecrement_succeedsWhileStockLasts_thenAffectsZeroRows()
    {
        var t = await db.TohumOlusturAsync();
        var parca = await db.ParcaOlusturAsync();
        await using (var kur = db.YeniBaglam())
        {
            var yuklu = await kur.Parcalar.SingleAsync(p => p.Id == parca.Id);
            kur.StokHareketleri.Add(yuklu.StokGirisiYap(3, t.KullaniciId, Simdi));
            await kur.SaveChangesAsync();
        }

        async Task<int> Dus(int adet)
        {
            await using var baglam = db.YeniBaglam();
            return await baglam.Parcalar
                .Where(p => p.Id == parca.Id && p.StokMiktari >= adet)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.StokMiktari, p => p.StokMiktari - adet));
        }

        Assert.Equal(1, await Dus(2));
        Assert.Equal(0, await Dus(2));

        await using var kontrol = db.YeniBaglam();
        Assert.Equal(1, (await kontrol.Parcalar.SingleAsync(p => p.Id == parca.Id)).StokMiktari);
    }

    [Fact]
    public async Task StokHareketi_wrongSign_isRejected()
    {
        var t = await db.TohumOlusturAsync();
        var parca = await db.ParcaOlusturAsync();

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "StokHareketi" ("ParcaId", "Miktar", "Tur", "KullaniciId", "Tarih")
            VALUES ({parca.Id}, -5, 'Giris', {t.KullaniciId}, {Simdi})
            """));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task StokHareketi_orderMovementWithoutOrderId_isRejected()
    {
        var t = await db.TohumOlusturAsync();
        var parca = await db.ParcaOlusturAsync();

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "StokHareketi" ("ParcaId", "Miktar", "Tur", "KullaniciId", "Tarih")
            VALUES ({parca.Id}, -1, 'IsEmriKullanim', {t.KullaniciId}, {Simdi})
            """));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task KullanilanParca_keepsSnapshotAfterCatalogPriceChanges()
    {
        var t = await db.TohumOlusturAsync();
        var isEmri = await db.IsEmriOlusturAsync(t);
        var parca = await db.ParcaOlusturAsync(fiyat: 1500m, garanti: 180);

        await using (var baglam = db.YeniBaglam())
        {
            baglam.KullanilanParcalar.Add(KullanilanParca.Ekle(isEmri, parca, 2, Simdi));
            await baglam.SaveChangesAsync();
        }

        await using (var guncelle = db.YeniBaglam())
        {
            var yuklu = await guncelle.Parcalar.SingleAsync(p => p.Id == parca.Id);
            yuklu.KartBilgisiGuncelle(yuklu.Ad, yuklu.ParcaTuru, null, 2500m, 2, 365);
            await guncelle.SaveChangesAsync();
        }

        await using var kontrol = db.YeniBaglam();
        var satir = await kontrol.KullanilanParcalar.SingleAsync(k => k.IsEmriId == isEmri.Id);
        Assert.Equal(1500m, satir.BirimFiyat);
        Assert.Equal(180, satir.GarantiGun);
        Assert.Equal(3000m, satir.Tutar);
    }

    [Fact]
    public async Task KullanilanParca_zeroQuantity_isRejected()
    {
        var t = await db.TohumOlusturAsync();
        var isEmri = await db.IsEmriOlusturAsync(t);
        var parca = await db.ParcaOlusturAsync();

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "KullanilanParca" ("IsEmriId", "ParcaId", "Adet", "BirimFiyat", "GarantiGun", "EklenmeTarihi")
            VALUES ({isEmri.Id}, {parca.Id}, 0, 10, 0, {Simdi})
            """));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task IsEmriHizmeti_negativeFee_isRejected()
    {
        var t = await db.TohumOlusturAsync();
        var isEmri = await db.IsEmriOlusturAsync(t);
        var hizmet = new HizmetKalemi("İşçilik", 100m, 30);
        await using var kur = db.YeniBaglam();
        kur.HizmetKalemleri.Add(hizmet);
        await kur.SaveChangesAsync();

        var kod = await HataKodu(() => kur.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "IsEmriHizmeti" ("IsEmriId", "HizmetKalemiId", "Ucret", "GarantiGun", "EklenmeTarihi")
            VALUES ({isEmri.Id}, {hizmet.Id}, -1, 0, {Simdi})
            """));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task Odeme_zeroAmount_isRejected()
    {
        var t = await db.TohumOlusturAsync();
        var isEmri = await db.IsEmriOlusturAsync(t);

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Odeme" ("IsEmriId", "Tur", "Yontem", "Tutar", "Tarih", "KullaniciId")
            VALUES ({isEmri.Id}, 'Nihai', 'Nakit', 0, {Simdi}, {t.KullaniciId})
            """));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task KategoriParcaEslemesi_duplicatePair_isRejected()
    {
        var kategori = new ArizaKategorisi($"Kat {Guid.NewGuid():N}"[..20], 24);
        await using var baglam = db.YeniBaglam();
        baglam.ArizaKategorileri.Add(kategori);
        await baglam.SaveChangesAsync();
        baglam.KategoriParcaEslemeleri.Add(new KategoriParcaEslemesi(kategori.Id, "Ekran"));
        await baglam.SaveChangesAsync();

        await using var ikinci = db.YeniBaglam();
        ikinci.KategoriParcaEslemeleri.Add(new KategoriParcaEslemesi(kategori.Id, "Ekran"));

        Assert.Equal(BenzersizIhlali, await HataKodu(() => ikinci.SaveChangesAsync()));
    }

    [Fact]
    public async Task Parca_referencedByOrderLine_cannotBeDeleted()
    {
        var t = await db.TohumOlusturAsync();
        var isEmri = await db.IsEmriOlusturAsync(t);
        var parca = await db.ParcaOlusturAsync();
        await using var baglam = db.YeniBaglam();
        baglam.KullanilanParcalar.Add(KullanilanParca.Ekle(isEmri, parca, 1, Simdi));
        await baglam.SaveChangesAsync();

        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"DELETE FROM \"Parca\" WHERE \"Id\" = {parca.Id}"));

        Assert.Equal(YabanciAnahtarIhlali, kod);
    }

    [Fact]
    public async Task EndToEnd_totalAndBalance_areComputedFromPersistedRows()
    {
        var t = await db.TohumOlusturAsync();
        var isEmri = await db.IsEmriOlusturAsync(t);
        var parca = await db.ParcaOlusturAsync(fiyat: 1500m);
        var hizmet = new HizmetKalemi("Ekran değişimi işçiliği", 300m, 90);

        await using (var yaz = db.YeniBaglam())
        {
            yaz.HizmetKalemleri.Add(hizmet);
            await yaz.SaveChangesAsync();
            yaz.KullanilanParcalar.Add(KullanilanParca.Ekle(isEmri, parca, 2, Simdi));
            yaz.IsEmriHizmetleri.Add(IsEmriHizmeti.Ekle(isEmri, hizmet, Simdi, ucret: 350m));
            yaz.Odemeler.Add(Odeme.Olustur(isEmri, OdemeTuru.Kapora, OdemeYontemi.Nakit, 200m, t.KullaniciId, Simdi, 0m));
            yaz.Odemeler.Add(Odeme.Olustur(isEmri, OdemeTuru.Iade, OdemeYontemi.Nakit, 50m, t.KullaniciId, Simdi, 200m));
            await yaz.SaveChangesAsync();
        }

        await using var oku = db.YeniBaglam();
        var yuklu = await oku.IsEmirleri.SingleAsync(i => i.Id == isEmri.Id);
        var parcalar = await oku.KullanilanParcalar.Where(k => k.IsEmriId == isEmri.Id).ToListAsync();
        var hizmetler = await oku.IsEmriHizmetleri.Where(h => h.IsEmriId == isEmri.Id).ToListAsync();
        var odemeler = await oku.Odemeler.Where(o => o.IsEmriId == isEmri.Id).ToListAsync();

        var toplam = Ucretlendirme.Toplam(yuklu, parcalar, hizmetler);
        var net = Ucretlendirme.NetOdenen(odemeler);

        Assert.Equal(3350m, toplam);
        Assert.Equal(150m, net);
        Assert.Equal(3200m, Ucretlendirme.Bakiye(toplam, net));
    }
}
