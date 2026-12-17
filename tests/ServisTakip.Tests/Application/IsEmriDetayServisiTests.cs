using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Tests.Application;

public class IsEmriDetayServisiTests
{
    private static readonly Oturum Resepsiyon = new(5, "resp", "R", Rol.Resepsiyon);
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);
    private static readonly Oturum Teknisyen7 = new(7, "tek7", "T7", Rol.Teknisyen);

    private sealed class SahteDeposu(IsEmriDetayHam? detay) : IIsEmriSorguDeposu
    {
        public int? SorulanId { get; private set; }

        public Task<IsEmriHamSayfa> ListeleAsync(IsEmriListeSorgusu sorgu, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<IsEmriDetayHam?> DetayGetirAsync(int isEmriId, CancellationToken ct = default)
        {
            SorulanId = isEmriId;
            return Task.FromResult(detay);
        }
    }

    private static readonly DateTime Acilis = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    private static IsEmriDetayHam Ham(
        IsEmriDurumu durum = IsEmriDurumu.Onarimda,
        IsEmriSonucu? sonuc = null,
        int? teknisyenId = 7,
        decimal parca = 1000m,
        decimal hizmet = 300m,
        decimal kaporaNihai = 800m,
        decimal iade = 100m,
        bool muayeneAlinir = false,
        decimal muayene = 0m,
        DateTime? teslim = null,
        int parcaGaranti = 90,
        AiSonucDurumu aiDurum = AiSonucDurumu.Cagrilmadi,
        int? aiOnerilen = null,
        int? onayli = null) =>
        new(
            Id: 42, IsEmriNo: "2026-000042", Durum: durum, Sonuc: sonuc,
            AcilisTarihi: new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc), TeslimTarihi: teslim,
            MusteriId: 10, MusteriAdSoyad: "Ali Veli", MusteriTelefon: "5321112233",
            CihazId: 20, CihazTuru: CihazTuru.Telefon, CihazMarka: "Apple", CihazModel: "iPhone 13",
            Imei1: "356938035643809", Imei2: null, SeriNo: null,
            TeknisyenId: teknisyenId, TeknisyenAdSoyad: teknisyenId is null ? null : "Tamer Teknik", OlusturanAdSoyad: "Recep Siyon",
            ArizaSikayeti: "Ekran kırık", Aksesuarlar: "Kılıf", OnDurum: "Çizik var", KilitHesapOnayi: true, VeriKaybiOnayi: false,
            ArizaTespiti: null, TahminiUcret: null, MuayeneUcretiAlinir: muayeneAlinir, MuayeneUcreti: muayene,
            OncekiIsEmriId: null, OncekiIsEmriNo: null,
            Parcalar: parca > 0 ? [new ParcaSatiri(1, 5, "Ekran", 1, parca, parcaGaranti, Acilis)] : [],
            Hizmetler: hizmet > 0 ? [new HizmetSatiri(1, 3, "İşçilik", hizmet, 30, Acilis)] : [],
            Odemeler:
            [
                .. kaporaNihai > 0 ? [new OdemeSatiri(1, OdemeTuru.Kapora, OdemeYontemi.Nakit, kaporaNihai, Acilis, "Recep Siyon", null)] : Array.Empty<OdemeSatiri>(),
                .. iade > 0 ? [new OdemeSatiri(2, OdemeTuru.Iade, OdemeYontemi.Nakit, iade, Acilis, "Recep Siyon", "yanlış")] : Array.Empty<OdemeSatiri>(),
            ],
            DurumGecmisi:
            [
                new DurumGecmisiSatiri(null, IsEmriDurumu.Beklemede, "Recep Siyon", new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc), false, null),
            ],
            AiDurum: aiDurum, AiOnerilenKategoriId: aiOnerilen, OnayliKategoriId: onayli);

    [Fact]
    public async Task Detay_computesTotalNetPaidAndBalanceWithTheSingleFormula()
    {
        var servis = new IsEmriSorguServisi(new SahteDeposu(Ham()));

        var d = await servis.DetayAsync(42, Yonetici);

        Assert.Equal(1300m, d.Toplam);
        Assert.Equal(700m, d.NetOdenen);
        Assert.Equal(600m, d.Bakiye);
    }

    [Fact]
    public async Task Detay_cancelledOrder_totalIsOnlyInspectionFeeWhenCharged()
    {
        var servis = new IsEmriSorguServisi(new SahteDeposu(
            Ham(IsEmriDurumu.Iptal, IsEmriSonucu.Iptal, parca: 500m, hizmet: 0m, kaporaNihai: 0m, iade: 0m, muayeneAlinir: true, muayene: 150m)));

        var d = await servis.DetayAsync(42, Yonetici);

        Assert.Equal(150m, d.Toplam);
        Assert.Equal(150m, d.Bakiye);
    }

    [Fact]
    public async Task Detay_copiesAiResultAndApprovedCategory()
    {
        var servis = new IsEmriSorguServisi(new SahteDeposu(Ham(aiDurum: AiSonucDurumu.Onerildi, aiOnerilen: 3, onayli: 4)));

        var d = await servis.DetayAsync(42, Resepsiyon);

        Assert.Equal((AiSonucDurumu.Onerildi, 3, 4), (d.AiDurum, d.AiOnerilenKategoriId, d.OnayliKategoriId));
    }

    [Fact]
    public async Task Detay_copiesFieldsAndHistory()
    {
        var servis = new IsEmriSorguServisi(new SahteDeposu(Ham()));

        var d = await servis.DetayAsync(42, Resepsiyon);

        Assert.Equal("2026-000042", d.IsEmriNo);
        Assert.Equal("Ali Veli", d.MusteriAdSoyad);
        Assert.Equal("Apple", d.CihazMarka);
        Assert.Equal("Tamer Teknik", d.TeknisyenAdSoyad);
        Assert.Equal("Ekran kırık", d.ArizaSikayeti);
        Assert.Single(d.DurumGecmisi);
    }

    [Fact]
    public async Task Detay_netPaidSubtractsRefundsAndRowsAreCopied()
    {
        var servis = new IsEmriSorguServisi(new SahteDeposu(Ham(parca: 1000m, hizmet: 300m, kaporaNihai: 800m, iade: 100m)));

        var d = await servis.DetayAsync(42, Yonetici);

        Assert.Equal(["Ekran"], d.Parcalar.Select(p => p.Ad));
        Assert.Equal(1000m, d.Parcalar[0].Tutar);
        Assert.Equal(["İşçilik"], d.Hizmetler.Select(h => h.Ad));
        Assert.Equal([OdemeTuru.Kapora, OdemeTuru.Iade], d.Odemeler.Select(o => o.Tur));
    }

    [Fact]
    public async Task Detay_deliveredAndRepaired_warrantyEndsAtDeliveryPlusDays_zeroDaysHasNoEnd()
    {
        var teslim = new DateTime(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);
        var servis = new IsEmriSorguServisi(new SahteDeposu(Ham(IsEmriDurumu.TeslimEdildi, IsEmriSonucu.Onarildi, teslim: teslim, parcaGaranti: 90)));
        var garantisiz = new IsEmriSorguServisi(new SahteDeposu(Ham(IsEmriDurumu.TeslimEdildi, IsEmriSonucu.Onarildi, teslim: teslim, parcaGaranti: 0)));

        var d = await servis.DetayAsync(42, Yonetici);
        var g = await garantisiz.DetayAsync(42, Yonetici);

        Assert.True(d.GarantiGosterilir);
        Assert.Equal(teslim.AddDays(90), d.Parcalar[0].GarantiBitis);
        Assert.Equal(teslim.AddDays(30), d.Hizmetler[0].GarantiBitis);
        Assert.True(g.GarantiGosterilir);
        Assert.Null(g.Parcalar[0].GarantiBitis); // garanti dışı
    }

    [Theory]
    [InlineData(IsEmriDurumu.TeslimEdildi, IsEmriSonucu.Onarilamadi)]
    [InlineData(IsEmriDurumu.TeslimEdildi, IsEmriSonucu.Iptal)]
    [InlineData(IsEmriDurumu.Hazir, IsEmriSonucu.Onarildi)] // tutarsız kayıtta bile teslim edilmemişse garanti gösterilmez
    public async Task Detay_notDeliveredOrNotRepaired_showsNoWarranty(IsEmriDurumu durum, IsEmriSonucu sonuc)
    {
        var teslim = new DateTime(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);
        var servis = new IsEmriSorguServisi(new SahteDeposu(Ham(durum, sonuc, teslim: teslim)));

        var d = await servis.DetayAsync(42, Yonetici);

        Assert.False(d.GarantiGosterilir);
        Assert.Null(d.Parcalar[0].GarantiBitis);
    }

    [Fact]
    public async Task Detay_notYetDelivered_showsNoWarranty()
    {
        var servis = new IsEmriSorguServisi(new SahteDeposu(Ham(IsEmriDurumu.Hazir)));

        var d = await servis.DetayAsync(42, Yonetici);

        Assert.False(d.GarantiGosterilir);
        Assert.Null(d.Parcalar[0].GarantiBitis);
    }

    [Fact]
    public async Task Detay_missing_throwsNotFound()
    {
        var servis = new IsEmriSorguServisi(new SahteDeposu(null));

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => servis.DetayAsync(42, Yonetici));

        Assert.Equal("İş emri bulunamadı.", hata.Message);
    }

    [Fact]
    public async Task Detay_technicianSeesOnlyOwnAssignedOrder()
    {
        var baskasinin = new IsEmriSorguServisi(new SahteDeposu(Ham(teknisyenId: 9)));
        var atanmamis = new IsEmriSorguServisi(new SahteDeposu(Ham(teknisyenId: null)));
        var kendi = new IsEmriSorguServisi(new SahteDeposu(Ham(teknisyenId: 7)));

        await Assert.ThrowsAsync<DomainKuraliException>(() => baskasinin.DetayAsync(42, Teknisyen7));
        await Assert.ThrowsAsync<DomainKuraliException>(() => atanmamis.DetayAsync(42, Teknisyen7));
        Assert.Equal(42, (await kendi.DetayAsync(42, Teknisyen7)).Id);
    }

    [Theory]
    [InlineData(Rol.Resepsiyon)]
    [InlineData(Rol.Yonetici)]
    public async Task Detay_receptionAndManagerSeeAnyOrder(Rol rol)
    {
        var servis = new IsEmriSorguServisi(new SahteDeposu(Ham(teknisyenId: 9)));

        var d = await servis.DetayAsync(42, new Oturum(3, "x", "X", rol));

        Assert.Equal(42, d.Id);
    }
}
