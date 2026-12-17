using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Raporlar;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Tests.Application.Raporlar;

/// <summary>R1, R2, R4: tarih aralığı, Türkiye saatiyle ay sınırı, yetki.</summary>
public class RaporServisiTests
{
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);
    private static readonly Oturum Resepsiyon = new(2, "recep", "R", Rol.Resepsiyon);

    private sealed class SahteDepo : IRaporDeposu
    {
        public List<OdemeKaydi> Odemeler { get; } = [];
        public List<DurumAdedi> Acik { get; } = [];
        public List<ParcaKullanimi> Parcalar { get; } = [];
        public (DateTime Bas, DateTime Bit)? SonAralik { get; private set; }
        public int? SonIlk { get; private set; }

        public Task<IReadOnlyList<OdemeKaydi>> OdemeleriGetirAsync(DateTime b, DateTime e, CancellationToken ct = default)
        {
            SonAralik = (b, e);
            return Task.FromResult<IReadOnlyList<OdemeKaydi>>([.. Odemeler.Where(o => o.TarihUtc >= b && o.TarihUtc < e)]);
        }

        public Task<IReadOnlyList<DurumAdedi>> AcikIsEmriSayilariAsync(DateTime b, DateTime e, CancellationToken ct = default)
        {
            SonAralik = (b, e);
            return Task.FromResult<IReadOnlyList<DurumAdedi>>([.. Acik]);
        }

        public Task<IReadOnlyList<ParcaKullanimi>> ParcaKullanimlariAsync(DateTime b, DateTime e, int ilk, CancellationToken ct = default)
        {
            SonAralik = (b, e);
            SonIlk = ilk;
            return Task.FromResult<IReadOnlyList<ParcaKullanimi>>([.. Parcalar]);
        }
    }

    private static DateTime Utc(int y, int ay, int gun, int saat = 0, int dk = 0) => new(y, ay, gun, saat, dk, 0, DateTimeKind.Utc);

    [Fact]
    public async Task AylikGelir_sumsNetCollectionPerLocalMonth_includingEmptyMonths()
    {
        var depo = new SahteDepo();
        depo.Odemeler.AddRange(
        [
            new(Utc(2026, 10, 5, 9), OdemeTuru.Kapora, 300m),
            new(Utc(2026, 10, 20, 9), OdemeTuru.Nihai, 700m),
            new(Utc(2026, 10, 21, 9), OdemeTuru.Iade, 100m),
            new(Utc(2026, 12, 2, 9), OdemeTuru.Nihai, 500m),
        ]);
        var servis = new RaporServisi(depo);

        var rapor = await servis.AylikGelirAsync(new DateOnly(2026, 10, 1), new DateOnly(2026, 12, 31), Yonetici);

        Assert.Equal([(2026, 10, 1000m, 100m, 900m), (2026, 11, 0m, 0m, 0m), (2026, 12, 500m, 0m, 500m)],
            rapor.Aylar.Select(a => (a.Yil, a.Ay, a.Alinan, a.Iade, a.Net)));
        Assert.Equal(1400m, rapor.ToplamNet);
    }

    [Fact]
    public async Task AylikGelir_monthBoundaryIsTurkishLocalTime_notUtc()
    {
        var depo = new SahteDepo();
        // 30 Kasım 21:30 UTC = 1 Aralık 00:30 Türkiye → Aralık'a yazılır; 30 Kasım 20:59 UTC = 23:59 Türkiye → Kasım.
        depo.Odemeler.Add(new(Utc(2026, 11, 30, 21, 30), OdemeTuru.Nihai, 100m));
        depo.Odemeler.Add(new(Utc(2026, 11, 30, 20, 59), OdemeTuru.Nihai, 40m));
        var servis = new RaporServisi(depo);

        var rapor = await servis.AylikGelirAsync(new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 31), Yonetici);

        Assert.Equal([40m, 100m], rapor.Aylar.Select(a => a.Net));
    }

    [Fact]
    public async Task AylikGelir_queriesTheLocalDayRangeConvertedToUtc()
    {
        var depo = new SahteDepo();
        var servis = new RaporServisi(depo);

        await servis.AylikGelirAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Yonetici);

        Assert.Equal((Utc(2026, 11, 30, 21), Utc(2026, 12, 31, 21)), depo.SonAralik); // Türkiye UTC+3
    }

    [Fact]
    public async Task AylikGelir_partialMonthRange_countsOnlyPaymentsInsideTheRange()
    {
        var depo = new SahteDepo();
        depo.Odemeler.Add(new(Utc(2026, 12, 3, 9), OdemeTuru.Nihai, 100m));
        depo.Odemeler.Add(new(Utc(2026, 12, 20, 9), OdemeTuru.Nihai, 900m));
        var servis = new RaporServisi(depo);

        var rapor = await servis.AylikGelirAsync(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 31), Yonetici);

        Assert.Equal([900m], rapor.Aylar.Select(a => a.Net));
    }

    [Fact]
    public async Task AylikGelir_refundBiggerThanCollectionInMonth_isNegativeNet()
    {
        var depo = new SahteDepo();
        depo.Odemeler.Add(new(Utc(2026, 12, 20, 9), OdemeTuru.Iade, 250m));
        var servis = new RaporServisi(depo);

        var rapor = await servis.AylikGelirAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Yonetici);

        Assert.Equal(-250m, rapor.Aylar.Single().Net);
        Assert.Equal(-250m, rapor.ToplamNet);
    }

    [Fact]
    public async Task Reports_rejectReversedOrTooLongRanges_andNonManagers()
    {
        var servis = new RaporServisi(new SahteDepo());
        var bas = new DateOnly(2026, 12, 10);

        var ters = await Assert.ThrowsAsync<DomainKuraliException>(() => servis.AylikGelirAsync(bas, bas.AddDays(-1), Yonetici));
        var uzun = await Assert.ThrowsAsync<DomainKuraliException>(() => servis.AylikGelirAsync(bas, bas.AddYears(6), Yonetici));
        var yetkisiz = await Assert.ThrowsAsync<DomainKuraliException>(() => servis.AcikIsEmirleriAsync(bas, bas, Resepsiyon));
        var yetkisiz2 = await Assert.ThrowsAsync<DomainKuraliException>(() => servis.EnCokKullanilanParcalarAsync(bas, bas, Resepsiyon));

        Assert.Equal("Başlangıç tarihi bitiş tarihinden sonra olamaz.", ters.Message);
        Assert.Equal("Rapor aralığı en çok 5 yıl olabilir.", uzun.Message);
        Assert.Equal("Rapor görüntüleme yalnızca Yönetici tarafından yapılır.", yetkisiz.Message);
        Assert.Equal("Rapor görüntüleme yalnızca Yönetici tarafından yapılır.", yetkisiz2.Message);
    }

    [Fact]
    public async Task AcikIsEmirleri_ordersByWorkflowAndSumsTotal_withZeroCountsDropped()
    {
        var depo = new SahteDepo();
        depo.Acik.AddRange([new(IsEmriDurumu.Hazir, 2), new(IsEmriDurumu.Beklemede, 3), new(IsEmriDurumu.Iptal, 1), new(IsEmriDurumu.Onarimda, 0)]);
        var servis = new RaporServisi(depo);

        var rapor = await servis.AcikIsEmirleriAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Yonetici);

        Assert.Equal([IsEmriDurumu.Beklemede, IsEmriDurumu.Hazir, IsEmriDurumu.Iptal], rapor.Durumlar.Select(d => d.Durum));
        Assert.Equal(6, rapor.Toplam);
    }

    [Fact]
    public async Task AcikIsEmirleri_neverShowsDeliveredEvenIfStoreReturnsIt()
    {
        var depo = new SahteDepo();
        depo.Acik.AddRange([new(IsEmriDurumu.TeslimEdildi, 9), new(IsEmriDurumu.Beklemede, 1)]);
        var servis = new RaporServisi(depo);

        var rapor = await servis.AcikIsEmirleriAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Yonetici);

        Assert.Equal([IsEmriDurumu.Beklemede], rapor.Durumlar.Select(d => d.Durum));
        Assert.Equal(1, rapor.Toplam);
    }

    [Fact]
    public async Task EnCokKullanilanParcalar_passesTopCountAndKeepsStoreOrder()
    {
        var depo = new SahteDepo();
        depo.Parcalar.AddRange([new(1, "Ekran", 7, 5), new(2, "Pil", 4, 4)]);
        var servis = new RaporServisi(depo);

        var rapor = await servis.EnCokKullanilanParcalarAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Yonetici, ilk: 5);

        Assert.Equal(["Ekran", "Pil"], rapor.Parcalar.Select(p => p.Ad));
        Assert.Equal(5, depo.SonIlk);
        Assert.Equal((Utc(2026, 11, 30, 21), Utc(2026, 12, 31, 21)), depo.SonAralik);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task EnCokKullanilanParcalar_invalidTopCount_isRefused(int ilk)
    {
        var servis = new RaporServisi(new SahteDepo());

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(
            () => servis.EnCokKullanilanParcalarAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Yonetici, ilk));

        Assert.Equal("Listelenecek parça sayısı 1 ile 100 arasında olmalıdır.", hata.Message);
    }
}
