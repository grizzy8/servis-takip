using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Cihazlar;
using ServisTakip.Infrastructure.IsEmirleri;
using ServisTakip.Infrastructure.Kimlik;
using ServisTakip.Infrastructure.Musteriler;
using ServisTakip.Infrastructure.Persistence;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Persistence;

/// <summary>I4, R5 gercek PostgreSQL uzerinde: filtre, arama, sayfalama, toplam/bakiye ve N+1 olmadigi.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class IsEmriSorguVeritabaniTests(PostgresFixture db)
{
    private sealed class KomutSayaci : DbCommandInterceptor
    {
        public int Sayi { get; set; }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
        {
            Sayi++;
            return base.ReaderExecutingAsync(command, eventData, result, ct);
        }
    }

    private sealed class Ortam
    {
        public required IsEmriSorguServisi Sorgu { get; init; }
        public required KomutSayaci Sayac { get; init; }
        public required int O1 { get; init; }
        public required int O2 { get; init; }
        public required int O3 { get; init; }
        public required int MusteriA { get; init; }
        public required int TeknisyenId { get; init; }
        public required int KategoriId { get; init; }
    }

    private async Task<Ortam> KurAsync()
    {
        var baglanti = await db.YeniVeritabaniOlusturAsync();
        var sayac = new KomutSayaci();
        var provider = new ServiceCollection()
            .AddDbContextFactory<ServisTakipDbContext>(o => o.UseNpgsql(baglanti).AddInterceptors(sayac))
            .BuildServiceProvider();
        var fabrika = provider.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();
        var zaman = new SabitZaman(new DateTime(2026, 6, 14, 21, 30, 0, DateTimeKind.Utc));
        var musteriDeposu = new EfMusteriDeposu(fabrika);
        var cihazDeposu = new EfCihazDeposu(fabrika);
        var musteriServisi = new MusteriServisi(musteriDeposu);
        var cihazServisi = new CihazServisi(cihazDeposu, musteriDeposu);

        var a = (await musteriServisi.EkleAsync("Işık Demir", "5321110001")).Musteri!;
        var b = (await musteriServisi.EkleAsync("Ali Veli", "5321110002")).Musteri!;
        var telefon = (await cihazServisi.TelefonEkleAsync(a.Id, "Apple", "iPhone", "351234567890123", seriNo: "sna1")).Cihaz!;
        var pc = (await cihazServisi.BilgisayarEkleAsync(b.Id, "Lenovo", "T14", "pc-77")).Cihaz!;

        var yonetici = new Kullanici("admin", "h", "Admin", Rol.Yonetici);
        var resepsiyon = new Kullanici("resp", "h", "Resp", Rol.Resepsiyon);
        var teknisyen = new Kullanici("tek", "h", "Tamer Teknik", Rol.Teknisyen);
        await using (var baglam = fabrika.CreateDbContext())
        {
            baglam.Kullanicilar.AddRange(yonetici, resepsiyon, teknisyen);
            await baglam.SaveChangesAsync();
        }

        var yon = new Oturum(yonetici.Id, "admin", "A", Rol.Yonetici);
        var resp = new Oturum(resepsiyon.Id, "resp", "R", Rol.Resepsiyon);
        var tek = new Oturum(teknisyen.Id, "tek", "T", Rol.Teknisyen);

        var calistirici = new EfKilitliIsEmriCalistirici(fabrika);
        var acma = new IsEmriAcmaServisi(new EfIsEmriDeposu(fabrika), cihazDeposu, musteriDeposu, zaman);
        var islem = new IsEmriIslemServisi(calistirici, new EfKullaniciDeposu(fabrika), zaman);
        var parcaServisi = new ParcaKullanimServisi(calistirici, zaman);
        var hizmetServisi = new HizmetKullanimServisi(calistirici, zaman);
        var odemeServisi = new OdemeServisi(calistirici, zaman);

        // O1: yerel 15 Haziran 00:30, teknisyenli, Hazir, toplam 1300, odenen 800.
        var o1 = (await acma.AcAsync(new IsEmriAcmaIstegi(telefon.Id, "Ekran kırık", true, true, 0m, false), resp)).IsEmri.Id;
        await islem.TeknisyenAtaAsync(o1, teknisyen.Id, resp);
        await using (var baglam = fabrika.CreateDbContext())
        {
            var parca = new Parca("Ekran", "Ekran", 1000m, 1, 90);
            var hizmet = new HizmetKalemi("İşçilik", 300m, 30);
            baglam.AddRange(parca, hizmet);
            await baglam.SaveChangesAsync();
            baglam.Add(parca.StokGirisiYap(5, yonetici.Id, DateTime.UtcNow));
            await baglam.SaveChangesAsync();
            await parcaServisi.ParcaEkleAsync(o1, parca.Id, 1, tek);
            await hizmetServisi.HizmetEkleAsync(o1, hizmet.Id, tek);
        }

        await islem.DurumDegistirAsync(new DurumDegistirmeIstegi(o1, IsEmriDurumu.Hazir, "test"), yon);
        await odemeServisi.OdemeEkleAsync(o1, OdemeTuru.Kapora, OdemeYontemi.Nakit, 500m, resp);
        await odemeServisi.OdemeEkleAsync(o1, OdemeTuru.Nihai, OdemeYontemi.Kart, 300m, resp);

        // O2: yerel 15 Haziran 13:00, teknisyensiz, Beklemede, bilgisayar.
        zaman.Simdi = new DateTime(2026, 6, 15, 10, 0, 0, DateTimeKind.Utc);
        var o2 = (await acma.AcAsync(new IsEmriAcmaIstegi(pc.Id, "Açılmıyor", true, true, 0m, false), resp)).IsEmri.Id;
        var kategori = new ArizaKategorisi("Anakart", 4);
        await using (var baglam = fabrika.CreateDbContext())
        {
            baglam.ArizaKategorileri.Add(kategori);
            await baglam.SaveChangesAsync();
            var isEmri = await baglam.IsEmirleri.SingleAsync(i => i.Id == o2);
            isEmri.AiSonucuKaydet(AiSonucDurumu.Onerildi, kategori.Id);
            isEmri.OnayliKategoriBelirle(kategori.Id);
            await baglam.SaveChangesAsync();
        }

        // O3: yerel 16 Haziran, teknisyenli, Iptal, muayene 150 alinir.
        zaman.Simdi = new DateTime(2026, 6, 16, 10, 0, 0, DateTimeKind.Utc);
        var o3 = (await acma.AcAsync(new IsEmriAcmaIstegi(telefon.Id, "Şarj olmuyor", true, true, 150m, true), resp)).IsEmri.Id;
        await islem.TeknisyenAtaAsync(o3, teknisyen.Id, resp);
        await islem.DurumDegistirAsync(new DurumDegistirmeIstegi(o3, IsEmriDurumu.Iptal, "test"), yon);

        return new Ortam
        {
            Sorgu = new IsEmriSorguServisi(new EfIsEmriSorguDeposu(fabrika)),
            Sayac = sayac,
            O1 = o1,
            O2 = o2,
            O3 = o3,
            MusteriA = a.Id,
            TeknisyenId = teknisyen.Id,
            KategoriId = kategori.Id,
        };
    }

    private static int[] Idler(IsEmriListeSonucu s) => [.. s.Satirlar.Select(x => x.Id)];

    [Fact]
    public async Task Listele_noFilter_returnsNewestFirstWithTotalsAndBalances()
    {
        var o = await KurAsync();

        var sonuc = await o.Sorgu.ListeleAsync(new IsEmriListeIstegi());

        Assert.Equal([o.O3, o.O2, o.O1], Idler(sonuc));
        Assert.Equal(3, sonuc.ToplamKayit);
        var s1 = sonuc.Satirlar.Single(s => s.Id == o.O1);
        Assert.Equal((1300m, 800m, 500m), (s1.Toplam, s1.NetOdenen, s1.Bakiye));
        Assert.Equal("Işık Demir", s1.MusteriAdSoyad);
        Assert.Equal(("Apple", "iPhone"), (s1.CihazMarka, s1.CihazModel));
        Assert.Equal("Tamer Teknik", s1.TeknisyenAdSoyad);
        var s2 = sonuc.Satirlar.Single(s => s.Id == o.O2);
        Assert.Equal((0m, 0m, 0m), (s2.Toplam, s2.NetOdenen, s2.Bakiye));
        Assert.Null(s2.TeknisyenId);
        Assert.Null(s2.TeknisyenAdSoyad);
        var s3 = sonuc.Satirlar.Single(s => s.Id == o.O3);
        Assert.Equal((150m, 0m, 150m), (s3.Toplam, s3.NetOdenen, s3.Bakiye));
    }

    [Fact]
    public async Task Listele_statusTechnicianCustomerAndUnassignedFilters()
    {
        var o = await KurAsync();

        Assert.Equal([o.O1], Idler(await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(Durumlar: [IsEmriDurumu.Hazir]))));
        Assert.Equal([o.O3, o.O2], Idler(await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(Durumlar: [IsEmriDurumu.Beklemede, IsEmriDurumu.Iptal]))));
        Assert.Equal([o.O3, o.O1], Idler(await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(TeknisyenId: o.TeknisyenId))));
        Assert.Equal([o.O2], Idler(await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(SadeceAtanmamis: true))));
        Assert.Equal([o.O3, o.O1], Idler(await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(MusteriId: o.MusteriA))));
    }

    [Fact]
    public async Task Listele_filtersCombineWithAnd()
    {
        var o = await KurAsync();

        var sonuc = await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(
            Durumlar: [IsEmriDurumu.Hazir, IsEmriDurumu.Iptal], TeknisyenId: o.TeknisyenId, Arama: "iphone-yok"));
        Assert.Empty(sonuc.Satirlar);

        var bir = await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(
            Durumlar: [IsEmriDurumu.Hazir, IsEmriDurumu.Iptal], TeknisyenId: o.TeknisyenId, Arama: "ışık"));
        Assert.Equal([o.O3, o.O1], Idler(bir));
    }

    [Fact]
    public async Task Listele_technicianFilterWithOrderNumberSearch_findsTheTechniciansOrderAndOnlyThat()
    {
        var o = await KurAsync();

        // O3 teknisyenin işi: numarasıyla aranınca teknisyen süzgeciyle birlikte de bulunur.
        Assert.Equal([o.O3], Idler(await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(TeknisyenId: o.TeknisyenId, Arama: "000003"))));

        // O2 atanmamış: aynı süzgeçle numarasıyla aransa da gelmez (süzgeçler ile arama VE ile birleşir).
        Assert.Empty((await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(TeknisyenId: o.TeknisyenId, Arama: "000002"))).Satirlar);
    }

    [Fact]
    public async Task Listele_dateRange_usesTurkishLocalDays()
    {
        var o = await KurAsync();
        var gun15 = new DateOnly(2026, 6, 15);

        // O1 UTC'de 14 Haziran 21:30 ama Turkiye'de 15 Haziran 00:30.
        Assert.Equal([o.O2, o.O1], Idler(await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(BaslangicTarihi: gun15, BitisTarihi: gun15))));
        Assert.Empty((await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(BaslangicTarihi: new DateOnly(2026, 6, 14), BitisTarihi: new DateOnly(2026, 6, 14)))).Satirlar);
        Assert.Equal([o.O3], Idler(await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(BaslangicTarihi: new DateOnly(2026, 6, 16)))));
        Assert.Equal([o.O2, o.O1], Idler(await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(BitisTarihi: gun15))));
    }

    [Theory]
    [InlineData("2026-000002", 2)]
    [InlineData("000003", 3)]
    [InlineData("IŞIK", 31)]
    [InlineData("ışık demir", 31)]
    [InlineData("veli", 2)]
    [InlineData("7890123", 31)]
    [InlineData("351234567890123", 31)]
    [InlineData("pc-77", 2)]
    [InlineData("SNA1", 31)]
    [InlineData("yok-boyle-bir-sey", 0)]
    public async Task Listele_search_matchesNumberNameImeiAndSerial(string arama, int beklenenKod)
    {
        var o = await KurAsync();
        // 2 => yalniz O2, 3 => yalniz O3, 31 => O3 ve O1, 0 => bos
        int[] beklenen = beklenenKod switch
        {
            2 => [o.O2],
            3 => [o.O3],
            31 => [o.O3, o.O1],
            _ => [],
        };

        var sonuc = await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(Arama: arama));

        Assert.Equal(beklenen, Idler(sonuc));
    }

    [Fact]
    public async Task Listele_percentAndUnderscoreInSearchAreLiteral()
    {
        var o = await KurAsync();

        Assert.Empty((await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(Arama: "%"))).Satirlar);
        Assert.Empty((await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(Arama: "_"))).Satirlar);
    }

    [Fact]
    public async Task Listele_paging_returnsPagesInOrderWithTotalCount()
    {
        var o = await KurAsync();

        var birinci = await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(Sayfa: 1, SayfaBoyutu: 2));
        var ikinci = await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(Sayfa: 2, SayfaBoyutu: 2));
        var tasan = await o.Sorgu.ListeleAsync(new IsEmriListeIstegi(Sayfa: 5, SayfaBoyutu: 2));

        Assert.Equal([o.O3, o.O2], Idler(birinci));
        Assert.Equal([o.O1], Idler(ikinci));
        Assert.Equal((3, 2), (birinci.ToplamKayit, birinci.SayfaSayisi));
        Assert.Empty(tasan.Satirlar);
        Assert.Equal(3, tasan.ToplamKayit);
    }

    [Fact]
    public async Task Listele_runsAtMostTwoQueriesRegardlessOfRowCount_noNPlusOne()
    {
        var o = await KurAsync();
        o.Sayac.Sayi = 0;

        var sonuc = await o.Sorgu.ListeleAsync(new IsEmriListeIstegi());

        Assert.Equal(3, sonuc.Satirlar.Count);
        Assert.InRange(o.Sayac.Sayi, 1, 2);
    }

    private static readonly Oturum Gorenin = new(1, "admin", "A", Rol.Yonetici);

    [Fact]
    public async Task Detay_withTechnicianTotalsHistoryAndDevice_returnsEverythingInFixedQueryCount()
    {
        var o = await KurAsync();
        var onceki = o.Sayac.Sayi;

        var d = await o.Sorgu.DetayAsync(o.O1, Gorenin);

        Assert.Equal(6, o.Sayac.Sayi - onceki); // sabit sorgu sayısı: satır başına sorgu yok
        Assert.Equal((1300m, 800m, 500m), (d.Toplam, d.NetOdenen, d.Bakiye));
        Assert.Equal(("Işık Demir", "5321110001"), (d.MusteriAdSoyad, d.MusteriTelefon));
        Assert.Equal((CihazTuru.Telefon, "Apple", "iPhone"), (d.CihazTuru, d.CihazMarka, d.CihazModel));
        Assert.Equal("351234567890123", d.Imei1);
        Assert.Null(d.Imei2);
        Assert.Equal("SNA1", d.SeriNo, ignoreCase: true);
        Assert.Equal("Tamer Teknik", d.TeknisyenAdSoyad);
        Assert.Equal("Resp", d.OlusturanAdSoyad);
        Assert.Equal(IsEmriDurumu.Hazir, d.Durum);
        var parca = Assert.Single(d.Parcalar);
        Assert.Equal(("Ekran", 1, 1000m, 90), (parca.Ad, parca.Adet, parca.BirimFiyat, parca.GarantiGun));
        var hizmet = Assert.Single(d.Hizmetler);
        Assert.Equal(("İşçilik", 300m, 30), (hizmet.Ad, hizmet.Ucret, hizmet.GarantiGun));
        Assert.Equal([(OdemeTuru.Kapora, 500m), (OdemeTuru.Nihai, 300m)], d.Odemeler.Select(x => (x.Tur, x.Tutar)));
        Assert.All(d.Odemeler, x => Assert.Equal("Resp", x.KullaniciAdSoyad));
        Assert.False(d.GarantiGosterilir);
        Assert.Equal(2, d.DurumGecmisi.Count);
        Assert.Equal((null, IsEmriDurumu.Beklemede, "Resp", false), (d.DurumGecmisi[0].EskiDurum, d.DurumGecmisi[0].YeniDurum, d.DurumGecmisi[0].KullaniciAdSoyad, d.DurumGecmisi[0].YoneticiMudahalesi));
        Assert.Equal((IsEmriDurumu.Beklemede, IsEmriDurumu.Hazir, "Admin", true, "test"),
            (d.DurumGecmisi[1].EskiDurum, d.DurumGecmisi[1].YeniDurum, d.DurumGecmisi[1].KullaniciAdSoyad, d.DurumGecmisi[1].YoneticiMudahalesi, d.DurumGecmisi[1].Neden));
        Assert.True(d.DurumGecmisi[0].Tarih <= d.DurumGecmisi[1].Tarih);
    }

    [Fact]
    public async Task Detay_withoutTechnicianOnComputer_hasNullTechnicianAndNoImei()
    {
        var o = await KurAsync();

        var d = await o.Sorgu.DetayAsync(o.O2, Gorenin);

        Assert.Null(d.TeknisyenId);
        Assert.Null(d.TeknisyenAdSoyad);
        Assert.Equal(CihazTuru.Bilgisayar, d.CihazTuru);
        Assert.Null(d.Imei1);
        Assert.Equal("PC-77", d.SeriNo, ignoreCase: true);
        Assert.Null(d.OncekiIsEmriNo);
        Assert.Equal((0m, 0m, 0m), (d.Toplam, d.NetOdenen, d.Bakiye));
    }

    [Fact]
    public async Task Detay_returnsStoredAiResultAndApprovedCategory()
    {
        var o = await KurAsync();

        var ai = await o.Sorgu.DetayAsync(o.O2, Gorenin);
        var aiYok = await o.Sorgu.DetayAsync(o.O1, Gorenin);

        Assert.Equal((AiSonucDurumu.Onerildi, o.KategoriId, o.KategoriId), (ai.AiDurum, ai.AiOnerilenKategoriId, ai.OnayliKategoriId));
        Assert.Equal((AiSonucDurumu.Cagrilmadi, null, null), (aiYok.AiDurum, aiYok.AiOnerilenKategoriId, aiYok.OnayliKategoriId));
    }

    [Fact]
    public async Task Detay_cancelledWithInspectionFee_totalIsFee()
    {
        var o = await KurAsync();

        var d = await o.Sorgu.DetayAsync(o.O3, Gorenin);

        Assert.Equal((150m, 0m, 150m), (d.Toplam, d.NetOdenen, d.Bakiye));
    }

    [Fact]
    public async Task Detay_missingId_throwsNotFound()
    {
        var o = await KurAsync();

        await Assert.ThrowsAsync<ServisTakip.Domain.DomainKuraliException>(() => o.Sorgu.DetayAsync(999_999, Gorenin));
    }
}
