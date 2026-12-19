using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Raporlar;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure;
using ServisTakip.Infrastructure.Cihazlar;
using ServisTakip.Infrastructure.IsEmirleri;
using ServisTakip.Infrastructure.Musteriler;
using ServisTakip.Infrastructure.Persistence;
using ServisTakip.Infrastructure.Raporlar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Persistence;

/// <summary>Raporlar gerçek PostgreSQL üzerinde: R1 ödemeler, R2 açık iş emirleri, R4 parça kullanımı.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class RaporVeritabaniTests(PostgresFixture db)
{
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);
    private static readonly DateTime Acilis = new(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);

    private sealed class Ortam
    {
        public required RaporServisi Rapor { get; init; }
        public required IDbContextFactory<ServisTakipDbContext> Fabrika { get; init; }
        public required int Ekran { get; init; }
        public required int Pil { get; init; }
    }

    private async Task<Ortam> KurAsync()
    {
        var baglanti = await db.YeniVeritabaniOlusturAsync();
        var provider = new ServiceCollection().AddServisTakipVeriErisimi(baglanti).BuildServiceProvider();
        var fabrika = provider.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();
        var zaman = new SabitZaman(Acilis);
        var musteriDeposu = new EfMusteriDeposu(fabrika);
        var cihazDeposu = new EfCihazDeposu(fabrika);
        var musteri = (await new MusteriServisi(musteriDeposu).EkleAsync("Ali Veli", "5321234567")).Musteri!;
        var cihaz = (await new CihazServisi(cihazDeposu, musteriDeposu).TelefonEkleAsync(musteri.Id, "Apple", "iPhone")).Cihaz!;

        var kullanici = new Kullanici("admin", "hash", "Admin", Rol.Yonetici);
        var ekran = new Parca("Ekran", "Ekran", 1000m, 1, 90);
        var pil = new Parca("Pil", "Batarya", 300m, 1, 60);
        var anakart = new Parca("Anakart", "Anakart", 800m, 1, 90);
        await using (var baglam = fabrika.CreateDbContext())
        {
            baglam.Kullanicilar.Add(kullanici);
            baglam.AddRange(ekran, pil, anakart);
            await baglam.SaveChangesAsync();
        }

        var acma = new IsEmriAcmaServisi(new EfIsEmriDeposu(fabrika), cihazDeposu, musteriDeposu, zaman);
        var resp = new Oturum(kullanici.Id, "admin", "A", Rol.Resepsiyon);
        IsEmriAcmaIstegi Istek() => new(cihaz.Id, "Ekran kırık", true, true, 0m, false);

        // Teslim edilmiş, Onarıldı: Ekran x2 + Pil x1 (R4'e girer).
        var a = (await acma.AcAsync(Istek(), resp)).IsEmri.Id;
        // Teslim edilmiş ama kullanım aralık dışında değil; ikinci onarılmış iş: Ekran x1.
        zaman.Simdi = Acilis.AddHours(1);
        var b = (await acma.AcAsync(Istek(), resp)).IsEmri.Id;
        // Teslim edilmemiş (Hazır): parçası R4'e girmez, R2'de "Hazır" sayılır.
        zaman.Simdi = Acilis.AddHours(2);
        var c = (await acma.AcAsync(Istek(), resp)).IsEmri.Id;
        // Aralık dışında açılmış (önceki ay), Beklemede.
        zaman.Simdi = new DateTime(2026, 10, 1, 9, 0, 0, DateTimeKind.Utc);
        await acma.AcAsync(Istek(), resp);

        await using (var baglam = fabrika.CreateDbContext())
        {
            var ia = await baglam.IsEmirleri.SingleAsync(i => i.Id == a);
            var ib = await baglam.IsEmirleri.SingleAsync(i => i.Id == b);
            var ic = await baglam.IsEmirleri.SingleAsync(i => i.Id == c);
            baglam.Add(KullanilanParca.Ekle(ia, await baglam.Parcalar.SingleAsync(p => p.Id == ekran.Id), 2, Acilis.AddHours(1)));
            baglam.Add(KullanilanParca.Ekle(ia, await baglam.Parcalar.SingleAsync(p => p.Id == pil.Id), 1, Acilis.AddHours(1)));
            baglam.Add(KullanilanParca.Ekle(ia, await baglam.Parcalar.SingleAsync(p => p.Id == pil.Id), 1, Acilis.AddHours(1))); // aynı iş emrinde ikinci Pil satırı
            baglam.Add(KullanilanParca.Ekle(ib, await baglam.Parcalar.SingleAsync(p => p.Id == ekran.Id), 1, Acilis.AddHours(2)));
            baglam.Add(KullanilanParca.Ekle(ib, await baglam.Parcalar.SingleAsync(p => p.Id == anakart.Id), 1, Acilis.AddHours(2)));
            baglam.Add(KullanilanParca.Ekle(ic, await baglam.Parcalar.SingleAsync(p => p.Id == pil.Id), 5, Acilis.AddHours(3)));
            await baglam.SaveChangesAsync();

            var teslim = Acilis.AddDays(2);
            ia.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, kullanici.Id, teslim, "test", IsEmriSonucu.Onarildi, 0m);
            ib.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, kullanici.Id, teslim, "test", IsEmriSonucu.Onarildi, 0m);
            ic.DurumDegistir(IsEmriDurumu.Hazir, Rol.Yonetici, kullanici.Id, teslim, "test");

            // Ödemeler: Kasım sonu Türkiye ayı Aralık'a düşer (30 Kasım 21:30 UTC = 1 Aralık 00:30).
            baglam.Add(Odeme.Olustur(ia, OdemeTuru.Kapora, OdemeYontemi.Nakit, 400m, kullanici.Id, new DateTime(2026, 11, 30, 21, 30, 0, DateTimeKind.Utc), 0m));
            baglam.Add(Odeme.Olustur(ia, OdemeTuru.Nihai, OdemeYontemi.Kart, 600m, kullanici.Id, new DateTime(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc), 400m));
            baglam.Add(Odeme.Olustur(ia, OdemeTuru.Iade, OdemeYontemi.Nakit, 100m, kullanici.Id, new DateTime(2026, 12, 13, 9, 0, 0, DateTimeKind.Utc), 1000m));
            await baglam.SaveChangesAsync();
        }

        return new Ortam { Rapor = new RaporServisi(new EfRaporDeposu(fabrika)), Fabrika = fabrika, Ekran = ekran.Id, Pil = pil.Id };
    }

    [Fact]
    public async Task AylikGelir_usesPaymentDateInTurkishMonths_notOrderDates()
    {
        var o = await KurAsync();

        var rapor = await o.Rapor.AylikGelirAsync(new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 31), Yonetici);

        Assert.Equal([(2026, 11, 0m), (2026, 12, 900m)], rapor.Aylar.Select(a => (a.Yil, a.Ay, a.Net)));
    }

    [Fact]
    public async Task AcikIsEmirleri_countsByStatus_excludingDeliveredAndOutOfRange()
    {
        var o = await KurAsync();

        var rapor = await o.Rapor.AcikIsEmirleriAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Yonetici);

        Assert.Equal([(IsEmriDurumu.Hazir, 1)], rapor.Durumlar.Select(d => (d.Durum, d.Adet)));
        Assert.Equal(1, rapor.Toplam);
    }

    [Fact]
    public async Task AcikIsEmirleri_wholeRange_includesTheOctoberOrderAsPending()
    {
        var o = await KurAsync();

        var rapor = await o.Rapor.AcikIsEmirleriAsync(new DateOnly(2026, 10, 1), new DateOnly(2026, 12, 31), Yonetici);

        Assert.Equal([(IsEmriDurumu.Beklemede, 1), (IsEmriDurumu.Hazir, 1)], rapor.Durumlar.Select(d => (d.Durum, d.Adet)));
    }

    [Fact]
    public async Task EnCokKullanilanParcalar_countsOnlyRepairedOrders_orderedByQuantity()
    {
        var o = await KurAsync();

        var rapor = await o.Rapor.EnCokKullanilanParcalarAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Yonetici);

        // Ekran: iki iş emrinde 2 + 1 = 3 adet; Pil: tek onarılmış iş emrinde iki satır (1 + 1 = 2 adet, 1 iş emri);
        // hazır iş emrindeki 5 Pil sayılmaz; Anakart 1.
        Assert.Equal([("Ekran", 3, 2), ("Pil", 2, 1), ("Anakart", 1, 1)], rapor.Parcalar.Select(p => (p.Ad, p.ToplamAdet, p.IsEmriSayisi)));
    }

    [Fact]
    public async Task EnCokKullanilanParcalar_topCountLimitsRows_andRangeFiltersByUsageDate()
    {
        var o = await KurAsync();

        var ilkBir = await o.Rapor.EnCokKullanilanParcalarAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Yonetici, ilk: 1);
        var bosAralik = await o.Rapor.EnCokKullanilanParcalarAsync(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), Yonetici);

        Assert.Equal(["Ekran"], ilkBir.Parcalar.Select(p => p.Ad));
        Assert.Empty(bosAralik.Parcalar);
    }

    [Fact]
    public async Task Depo_acikIsEmirleri_neverReturnsDelivered_evenWhenTheyAreInRange()
    {
        var o = await KurAsync();
        var depo = new EfRaporDeposu(o.Fabrika);

        var sayilar = await depo.AcikIsEmriSayilariAsync(Acilis.AddDays(-1), Acilis.AddDays(1));

        Assert.Equal([(IsEmriDurumu.Hazir, 1)], sayilar.Select(s => (s.Durum, s.Adet)));
    }

    [Fact]
    public async Task Depo_odemeler_rangeIsStartInclusiveEndExclusive()
    {
        var o = await KurAsync();
        var depo = new EfRaporDeposu(o.Fabrika);
        var ikinciOdeme = new DateTime(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

        var dahil = await depo.OdemeleriGetirAsync(ikinciOdeme, ikinciOdeme.AddSeconds(1));
        var haric = await depo.OdemeleriGetirAsync(new DateTime(2026, 11, 30, 21, 30, 0, DateTimeKind.Utc), ikinciOdeme); // başlangıç dahil (400), bitiş hariç (600 yok)

        Assert.Equal([600m], dahil.Select(x => x.Tutar));
        Assert.Equal([400m], haric.Select(x => x.Tutar));
    }
}
