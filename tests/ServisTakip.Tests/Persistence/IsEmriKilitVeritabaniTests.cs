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

/// <summary>B5, D4, I2 gercek PostgreSQL uzerinde: SELECT ... FOR UPDATE ile siralama, bakiyeli teslim, atama.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class IsEmriKilitVeritabaniTests(PostgresFixture db)
{
    private sealed class Ortam
    {
        public required IDbContextFactory<ServisTakipDbContext> Fabrika { get; init; }
        public required EfKilitliIsEmriCalistirici Calistirici { get; init; }
        public required IsEmriIslemServisi Islem { get; init; }
        public required IsEmriAcmaServisi Acma { get; init; }
        public required int CihazId { get; init; }
        public required int YoneticiId { get; init; }
        public required int ResepsiyonId { get; init; }
        public required int TeknisyenId { get; init; }

        public Oturum Resepsiyon => new(ResepsiyonId, "resp", "R", Rol.Resepsiyon);
        public Oturum Yonetici => new(YoneticiId, "admin", "A", Rol.Yonetici);

        public async Task<int> IsEmriAcAsync() =>
            (await Acma.AcAsync(new IsEmriAcmaIstegi(CihazId, "Ekran", true, true, 0m, false), Resepsiyon)).IsEmri.Id;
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
            Calistirici = calistirici,
            Islem = new IsEmriIslemServisi(calistirici, new EfKullaniciDeposu(fabrika), zaman),
            Acma = new IsEmriAcmaServisi(new EfIsEmriDeposu(fabrika), cihazDeposu, musteriDeposu, zaman),
            CihazId = cihaz.Id,
            YoneticiId = yonetici.Id,
            ResepsiyonId = resepsiyon.Id,
            TeknisyenId = teknisyen.Id,
        };
    }

    private static async Task ParcaEkleAsync(Ortam o, int isEmriId, decimal fiyat)
    {
        await using var baglam = o.Fabrika.CreateDbContext();
        var ie = await baglam.IsEmirleri.SingleAsync(i => i.Id == isEmriId);
        var parca = new Parca("Ekran", "Ekran", fiyat, 1, 90);
        baglam.Add(parca);
        await baglam.SaveChangesAsync();
        baglam.Add(KullanilanParca.Ekle(ie, parca, 1, DateTime.UtcNow));
        await baglam.SaveChangesAsync();
    }

    private static async Task OdemeEkleAsync(Ortam o, int isEmriId, decimal tutar)
    {
        await using var baglam = o.Fabrika.CreateDbContext();
        var ie = await baglam.IsEmirleri.SingleAsync(i => i.Id == isEmriId);
        baglam.Add(Odeme.Olustur(ie, OdemeTuru.Nihai, OdemeYontemi.Nakit, tutar, o.ResepsiyonId, DateTime.UtcNow, 0m));
        await baglam.SaveChangesAsync();
    }

    [Fact]
    public async Task TeknisyenAta_persistsAssignment()
    {
        var o = await KurAsync();
        var id = await o.IsEmriAcAsync();

        await o.Islem.TeknisyenAtaAsync(id, o.TeknisyenId, o.Resepsiyon);

        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Equal(o.TeknisyenId, (await baglam.IsEmirleri.SingleAsync()).TeknisyenId);
    }

    [Fact]
    public async Task DurumDegistir_writesStatusAndHistoryInOneTransaction()
    {
        var o = await KurAsync();
        var id = await o.IsEmriAcAsync();
        await o.Islem.TeknisyenAtaAsync(id, o.TeknisyenId, o.Resepsiyon);
        var teknisyen = new Oturum(o.TeknisyenId, "tek", "Tek", Rol.Teknisyen);

        await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(id, IsEmriDurumu.Incelemede), teknisyen);

        await using var baglam = o.Fabrika.CreateDbContext();
        var kayit = await baglam.IsEmirleri.Include(i => i.DurumGecmisi).SingleAsync();
        Assert.Equal(IsEmriDurumu.Incelemede, kayit.Durum);
        Assert.Equal(2, kayit.DurumGecmisi.Count);
        Assert.Equal(IsEmriDurumu.Beklemede, kayit.DurumGecmisi.Single(g => g.YeniDurum == IsEmriDurumu.Incelemede).EskiDurum);
    }

    [Fact]
    public async Task Teslim_withBalanceBlockedForReception_thenAllowedAfterPayment()
    {
        var o = await KurAsync();
        var id = await o.IsEmriAcAsync();
        await ParcaEkleAsync(o, id, 1000m);
        await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(id, IsEmriDurumu.Hazir, "test"), o.Yonetici);

        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(id, IsEmriDurumu.TeslimEdildi), o.Resepsiyon));

        await using (var baglam = o.Fabrika.CreateDbContext())
        {
            Assert.Equal(IsEmriDurumu.Hazir, (await baglam.IsEmirleri.SingleAsync()).Durum);
        }

        await OdemeEkleAsync(o, id, 1000m);
        var sonuc = await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(id, IsEmriDurumu.TeslimEdildi), o.Resepsiyon);

        Assert.Equal(IsEmriSonucu.Onarildi, sonuc.Sonuc);
        Assert.NotNull(sonuc.TeslimTarihi);
    }

    [Fact]
    public async Task Teslim_twoConcurrentAttempts_exactlyOneSucceedsAndTheOtherGetsRuleError()
    {
        var o = await KurAsync();
        var id = await o.IsEmriAcAsync();
        await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(id, IsEmriDurumu.Hazir, "test"), o.Yonetici);

        Task<string> Dene() => Task.Run(async () =>
        {
            try
            {
                await o.Islem.DurumDegistirAsync(new DurumDegistirmeIstegi(id, IsEmriDurumu.TeslimEdildi), o.Resepsiyon);
                return "basari";
            }
            catch (DomainKuraliException)
            {
                return "kural";
            }
        });

        var sonuclar = await Task.WhenAll(Dene(), Dene());

        Assert.Equal(["basari", "kural"], sonuclar.OrderBy(s => s));
        await using var baglam = o.Fabrika.CreateDbContext();
        var gecmis = (await baglam.IsEmirleri.Include(i => i.DurumGecmisi).SingleAsync()).DurumGecmisi;
        Assert.Single(gecmis, g => g.YeniDurum == IsEmriDurumu.TeslimEdildi);
    }

    [Fact]
    public async Task Calistirici_secondCallerOnSameOrderWaitsForRowLock_butOtherOrdersAreNotBlocked()
    {
        var o = await KurAsync();
        var birinci = await o.IsEmriAcAsync();
        var ikinci = await o.IsEmriAcAsync();
        using var girdi = new ManualResetEventSlim();
        using var birak = new ManualResetEventSlim();

        var tutan = Task.Run(() => o.Calistirici.CalistirAsync(birinci, _ =>
        {
            girdi.Set();
            birak.Wait(TimeSpan.FromSeconds(20));
            return 1;
        }));
        Assert.True(girdi.Wait(TimeSpan.FromSeconds(20)));

        var ayniKayit = Task.Run(() => o.Calistirici.CalistirAsync(birinci, _ => 2));
        var baskaKayit = Task.Run(() => o.Calistirici.CalistirAsync(ikinci, _ => 3));

        Assert.Equal(3, await baskaKayit.WaitAsync(TimeSpan.FromSeconds(10)));
        await SatirKilidiBekleyenOlanaKadarBekleAsync(o);
        Assert.False(ayniKayit.IsCompleted);

        birak.Set();
        Assert.Equal(1, await tutan);
        Assert.Equal(2, await ayniKayit.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    /// <summary>
    /// Sabit süre uyumak yerine, veritabanında gerçekten bir satır kilidi bekleyen oturum görülene kadar bekler;
    /// "ikinci çağıran bloklandı" iddiası böylece zamanlamaya değil gözlenen duruma dayanır.
    /// </summary>
    private static async Task SatirKilidiBekleyenOlanaKadarBekleAsync(Ortam ortam)
    {
        await using var baglam = ortam.Fabrika.CreateDbContext();
        var bitis = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < bitis)
        {
            var bekleyen = await baglam.Database
                .SqlQueryRaw<int>("SELECT count(*)::int AS \"Value\" FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'")
                .SingleAsync();
            if (bekleyen > 0)
            {
                return;
            }

            await Task.Delay(25);
        }

        Assert.Fail("Satır kilidi bekleyen bir işlem görülmedi.");
    }

    [Fact]
    public async Task Calistirici_ruleErrorInsideCallback_rollsBackEverything()
    {
        var o = await KurAsync();
        var id = await o.IsEmriAcAsync();

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Calistirici.CalistirAsync<int>(id, k =>
        {
            k.IsEmri.TeknisyenAta(o.TeknisyenId);
            throw new DomainKuraliException("iptal");
        }));

        await using var baglam = o.Fabrika.CreateDbContext();
        Assert.Null((await baglam.IsEmirleri.SingleAsync()).TeknisyenId);
    }

    [Fact]
    public async Task Calistirici_unknownOrder_throwsDomainRule()
    {
        var o = await KurAsync();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Calistirici.CalistirAsync(999, _ => 1));

        Assert.Contains("bulunamadı", hata.Message);
    }
}
