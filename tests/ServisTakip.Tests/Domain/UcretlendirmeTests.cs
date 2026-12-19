using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Hesaplama;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

/// <summary>docs/gereksinimler.md O1-O4.</summary>
public class UcretlendirmeTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    // O1: onarimli ya da sonuclanmamis -> parca + hizmet (muayene eklenmez)
    [Theory]
    [InlineData(IsEmriDurumu.Beklemede, null)]
    [InlineData(IsEmriDurumu.Onarimda, null)]
    [InlineData(IsEmriDurumu.Hazir, null)]
    [InlineData(IsEmriDurumu.TeslimEdildi, IsEmriSonucu.Onarildi)]
    public void Toplam_repairedOrOpen_isPartsPlusServices(IsEmriDurumu durum, IsEmriSonucu? sonuc)
    {
        var toplam = Ucretlendirme.Toplam(durum, sonuc, muayeneUcretiAlinir: true, muayeneUcreti: 100m, parcaToplami: 3000m, hizmetToplami: 300m);

        Assert.Equal(3300m, toplam);
    }

    // O2: onarimsiz kapanis (durum ya da sonuc) -> muayene ucreti ya da 0
    [Theory]
    [InlineData(IsEmriDurumu.Onarilamadi, null)]
    [InlineData(IsEmriDurumu.Iptal, null)]
    [InlineData(IsEmriDurumu.TeslimEdildi, IsEmriSonucu.Onarilamadi)]
    [InlineData(IsEmriDurumu.TeslimEdildi, IsEmriSonucu.Iptal)]
    public void Toplam_unrepairedClosure_isInspectionFeeWhenCharged(IsEmriDurumu durum, IsEmriSonucu? sonuc)
    {
        Assert.Equal(100m, Ucretlendirme.Toplam(durum, sonuc, true, 100m, 3000m, 300m));
        Assert.Equal(0m, Ucretlendirme.Toplam(durum, sonuc, false, 100m, 3000m, 300m));
    }

    [Fact]
    public void Toplam_forOrder_sumsLinesUsingSnapshotPrices()
    {
        var isEmri = IsEmri.Ac("2026-000002", 10, 1, "Ekran", true, true, 100m, true, Simdi);
        var parca = new Parca("Ekran", "Ekran", 1500m, 1, 0);
        var satirlar = new[] { KullanilanParca.Ekle(isEmri, parca, 2, Simdi) };
        var hizmetler = new[] { IsEmriHizmeti.Ekle(isEmri, new HizmetKalemi("İşçilik", 300m, 0), Simdi, ucret: 350m) };

        Assert.Equal(3350m, Ucretlendirme.Toplam(isEmri, satirlar, hizmetler));
    }

    [Fact]
    public void Toplam_forOrderWithoutLines_isZeroWhenOpen()
    {
        var isEmri = IsEmri.Ac("2026-000003", 10, 1, "Ekran", true, true, 100m, true, Simdi);

        Assert.Equal(0m, Ucretlendirme.Toplam(isEmri, [], []));
    }

    // O4: net odenen = (Kapora + Nihai) - Iade
    [Fact]
    public void NetOdenen_forPayments_subtractsRefunds()
    {
        var isEmri = IsEmri.Ac("2026-000004", 10, 1, "Ekran", true, true, 100m, true, Simdi);
        var odemeler = new List<Odeme>();
        odemeler.Add(Odeme.Olustur(isEmri, OdemeTuru.Kapora, OdemeYontemi.Nakit, 200m, 1, Simdi, 0m));
        odemeler.Add(Odeme.Olustur(isEmri, OdemeTuru.Nihai, OdemeYontemi.Kart, 500m, 1, Simdi, 200m));
        odemeler.Add(Odeme.Olustur(isEmri, OdemeTuru.Iade, OdemeYontemi.Nakit, 80m, 1, Simdi, 700m));

        Assert.Equal(620m, Ucretlendirme.NetOdenen(odemeler));
    }

    [Fact]
    public void NetOdenen_withoutPayments_isZero()
    {
        Assert.Equal(0m, Ucretlendirme.NetOdenen([]));
    }

    [Theory]
    [InlineData(3300, 1000, 2300)]
    [InlineData(3300, 3300, 0)]
    [InlineData(100, 150, -50)]
    public void Bakiye_isTotalMinusNetPaid(double toplam, double net, double beklenen)
    {
        Assert.Equal((decimal)beklenen, Ucretlendirme.Bakiye((decimal)toplam, (decimal)net));
    }

    [Fact]
    public void NetOdenen_primitiveOverload_matchesFormula()
    {
        Assert.Equal(620m, Ucretlendirme.NetOdenen(kaporaVeNihai: 700m, iade: 80m));
    }
}
