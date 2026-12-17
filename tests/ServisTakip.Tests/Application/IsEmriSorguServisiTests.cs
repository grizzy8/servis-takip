using ServisTakip.Application.IsEmirleri;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Tests.Application;

public class IsEmriSorguServisiTests
{
    private sealed class SahteSorguDeposu(params IsEmriListeHamSatiri[] satirlar) : IIsEmriSorguDeposu
    {
        public IsEmriListeSorgusu? SonSorgu { get; private set; }

        public Task<IsEmriHamSayfa> ListeleAsync(IsEmriListeSorgusu sorgu, CancellationToken ct = default)
        {
            SonSorgu = sorgu;
            return Task.FromResult(new IsEmriHamSayfa(satirlar, satirlar.Length));
        }

        public Task<IsEmriDetayHam?> DetayGetirAsync(int isEmriId, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static IsEmriListeHamSatiri Ham(
        IsEmriDurumu durum = IsEmriDurumu.Onarimda,
        IsEmriSonucu? sonuc = null,
        decimal parca = 0m,
        decimal hizmet = 0m,
        decimal kaporaNihai = 0m,
        decimal iade = 0m,
        bool muayeneAlinir = false,
        decimal muayene = 0m) =>
        new(1, "2026-000001", durum, sonuc, new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc), null,
            10, "Ali Veli", 20, "Apple", "iPhone", null, null, muayeneAlinir, muayene, parca, hizmet, kaporaNihai, iade);

    private static IsEmriSorguServisi Kur(SahteSorguDeposu depo) => new(depo);

    [Fact]
    public async Task Listele_computesTotalAndBalanceWithTheSingleFormula()
    {
        var depo = new SahteSorguDeposu(Ham(parca: 1000m, hizmet: 300m, kaporaNihai: 800m, iade: 100m));

        var sonuc = await Kur(depo).ListeleAsync(new IsEmriListeIstegi());

        var satir = Assert.Single(sonuc.Satirlar);
        Assert.Equal(1300m, satir.Toplam);
        Assert.Equal(700m, satir.NetOdenen);
        Assert.Equal(600m, satir.Bakiye);
    }

    [Theory]
    [InlineData(IsEmriDurumu.Iptal, null, true, 150, 150)]
    [InlineData(IsEmriDurumu.Onarilamadi, null, false, 150, 0)]
    [InlineData(IsEmriDurumu.TeslimEdildi, IsEmriSonucu.Iptal, true, 150, 150)]
    [InlineData(IsEmriDurumu.TeslimEdildi, IsEmriSonucu.Onarildi, true, 150, 1300)]
    public async Task Listele_unrepairedClosure_totalIsInspectionFeeOnly(
        IsEmriDurumu durum, IsEmriSonucu? sonucTuru, bool alinir, int muayene, int beklenenToplam)
    {
        var depo = new SahteSorguDeposu(Ham(durum, sonucTuru, parca: 1000m, hizmet: 300m, muayeneAlinir: alinir, muayene: muayene));

        var sonuc = await Kur(depo).ListeleAsync(new IsEmriListeIstegi());

        Assert.Equal(beklenenToplam, Assert.Single(sonuc.Satirlar).Toplam);
    }

    [Fact]
    public async Task Listele_overpaidOrder_hasNegativeBalance()
    {
        var depo = new SahteSorguDeposu(Ham(parca: 500m, kaporaNihai: 700m));

        var sonuc = await Kur(depo).ListeleAsync(new IsEmriListeIstegi());

        Assert.Equal(-200m, Assert.Single(sonuc.Satirlar).Bakiye);
    }

    [Theory]
    [InlineData(0, 0, 1, 50)]
    [InlineData(-4, -1, 1, 50)]
    [InlineData(3, 1000, 3, 200)]
    [InlineData(2, 25, 2, 25)]
    public async Task Listele_clampsPaging(int sayfa, int boyut, int beklenenSayfa, int beklenenBoyut)
    {
        var depo = new SahteSorguDeposu();

        var sonuc = await Kur(depo).ListeleAsync(new IsEmriListeIstegi(Sayfa: sayfa, SayfaBoyutu: boyut));

        Assert.Equal(beklenenSayfa, sonuc.Sayfa);
        Assert.Equal(beklenenBoyut, sonuc.SayfaBoyutu);
        Assert.Equal((beklenenSayfa - 1) * beklenenBoyut, depo.SonSorgu!.Atla);
        Assert.Equal(beklenenBoyut, depo.SonSorgu.Al);
    }

    [Fact]
    public async Task Listele_dateRange_isTurkishLocalDaysConvertedToUtcWithExclusiveEnd()
    {
        var depo = new SahteSorguDeposu();

        await Kur(depo).ListeleAsync(new IsEmriListeIstegi(
            BaslangicTarihi: new DateOnly(2026, 6, 15), BitisTarihi: new DateOnly(2026, 6, 15)));

        Assert.Equal(new DateTime(2026, 6, 14, 21, 0, 0, DateTimeKind.Utc), depo.SonSorgu!.AcilisBaslangicUtc);
        Assert.Equal(new DateTime(2026, 6, 15, 21, 0, 0, DateTimeKind.Utc), depo.SonSorgu.AcilisBitisUtcHaric);
    }

    [Fact]
    public async Task Listele_openEndedRanges_leaveTheOtherBoundNull()
    {
        var depo = new SahteSorguDeposu();

        await Kur(depo).ListeleAsync(new IsEmriListeIstegi(BaslangicTarihi: new DateOnly(2026, 6, 15)));
        Assert.NotNull(depo.SonSorgu!.AcilisBaslangicUtc);
        Assert.Null(depo.SonSorgu.AcilisBitisUtcHaric);

        await Kur(depo).ListeleAsync(new IsEmriListeIstegi(BitisTarihi: new DateOnly(2026, 6, 15)));
        Assert.Null(depo.SonSorgu.AcilisBaslangicUtc);
        Assert.NotNull(depo.SonSorgu.AcilisBitisUtcHaric);
    }

    [Fact]
    public async Task Listele_startAfterEnd_isRejected()
    {
        var depo = new SahteSorguDeposu();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => Kur(depo).ListeleAsync(
            new IsEmriListeIstegi(BaslangicTarihi: new DateOnly(2026, 6, 16), BitisTarihi: new DateOnly(2026, 6, 15))));

        Assert.Contains("Başlangıç tarihi", hata.Message);
        Assert.Null(depo.SonSorgu);
    }

    [Fact]
    public async Task Listele_passesFiltersAndNormalizedSearchToTheStore()
    {
        var depo = new SahteSorguDeposu();

        await Kur(depo).ListeleAsync(new IsEmriListeIstegi(
            Durumlar: [IsEmriDurumu.Beklemede, IsEmriDurumu.Hazir], TeknisyenId: 7, MusteriId: 3, Arama: "IŞIK"));

        var sorgu = depo.SonSorgu!;
        Assert.Equal([IsEmriDurumu.Beklemede, IsEmriDurumu.Hazir], sorgu.Durumlar);
        Assert.Equal(7, sorgu.TeknisyenId);
        Assert.Equal(3, sorgu.MusteriId);
        Assert.Equal("isik", sorgu.Arama!.AdNorm);
    }

    [Fact]
    public async Task Listele_emptyStatusSet_meansNoStatusFilter()
    {
        var depo = new SahteSorguDeposu();

        await Kur(depo).ListeleAsync(new IsEmriListeIstegi(Durumlar: []));

        Assert.Null(depo.SonSorgu!.Durumlar);
    }

    [Fact]
    public async Task Listele_unassignedOnlyTogetherWithTechnician_isContradictory()
    {
        var depo = new SahteSorguDeposu();

        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            Kur(depo).ListeleAsync(new IsEmriListeIstegi(TeknisyenId: 7, SadeceAtanmamis: true)));
    }
}
