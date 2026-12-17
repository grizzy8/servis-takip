using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Sunum;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Enums;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application.Sunum;

/// <summary>Parça ve stok yönetimi sayfası (P1-P6): liste, kart, stok girişi/düzeltme, pasifleştirme.</summary>
public class ParcaSayfasiPresenterTests
{
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);
    private static readonly Oturum Resepsiyon = new(3, "recep", "R", Rol.Resepsiyon);

    private sealed class Ortam
    {
        public SahteParcaGorunumu Gorunum { get; } = new();
        public SahteParcaKatalogu Parcalar { get; } = new();
        public SahteKategoriParcaEslemeleri Eslemeler { get; } = new();
        public List<Exception> Gunluk { get; } = [];
        public ParcaSayfasiPresenter Presenter { get; }

        public Ortam(Oturum? oturum = null)
        {
            // Türler: kategori eşlemelerinden Ekran, Batarya; Ekran paneli (stok 5, eşik 2), Pil (stok 1, eşik 2 → kritik), Eski kasa (pasif)
            Eslemeler.Tohumla(1, "Ekran");
            Eslemeler.Tohumla(2, "Batarya");
            Parcalar.Tohumla("Ekran paneli", 1500m, stok: 5, garantiGun: 90, tur: "Ekran", kritikEsik: 2);
            Parcalar.Tohumla("Pil", 400m, stok: 1, garantiGun: 60, tur: "Batarya", kritikEsik: 2);
            Parcalar.Tohumla("Eski kasa", 50m, stok: 0, aktif: false, tur: "Kasa", kritikEsik: 1);
            var katalog = new KatalogServisi(Parcalar, new SahteHizmetKatalogu(), Eslemeler, new SabitZaman(new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc)));
            Presenter = new ParcaSayfasiPresenter(Gorunum, katalog, oturum ?? Yonetici, Gunluk.Add);
        }
    }

    [Fact]
    public async Task Yukle_default_showsActivePartsOrderedByNameWithCriticalFlag()
    {
        var o = new Ortam();

        await o.Presenter.YukleAsync();

        Assert.Equal(["Ekran paneli", "Pil"], o.Gorunum.Son.Select(p => p.Ad));
        var pil = o.Gorunum.Son.Single(p => p.Ad == "Pil");
        Assert.Equal(("Batarya", 1, 2, 400m, 60, true), (pil.Tur, pil.Stok, pil.KritikEsik, pil.BirimFiyat, pil.GarantiGun, pil.Kritik));
        Assert.False(o.Gorunum.Son.Single(p => p.Ad == "Ekran paneli").Kritik);
    }

    [Fact]
    public async Task Yukle_showPassive_includesPassiveParts_andPassiveIsNeverCritical()
    {
        var o = new Ortam();
        o.Gorunum.PasifleriGoster = true;

        await o.Presenter.YukleAsync();

        var eski = o.Gorunum.Son.Single(p => p.Ad == "Eski kasa");
        Assert.Equal(3, o.Gorunum.Son.Count);
        Assert.False(eski.Aktif);
        Assert.False(eski.Kritik); // stok 0 <= eşik 1 ama pasif: kritik listesine girmez (P5)
    }

    [Fact]
    public async Task Yukle_onlyCritical_showsOnlyActivePartsAtOrBelowThreshold()
    {
        var o = new Ortam();
        o.Gorunum.PasifleriGoster = true;
        o.Gorunum.SadeceKritik = true;

        await o.Presenter.YukleAsync();

        Assert.Equal(["Pil"], o.Gorunum.Son.Select(p => p.Ad));
    }

    [Fact]
    public async Task Yukle_stockExactlyAtThreshold_isCritical_oneAboveIsNot()
    {
        var o = new Ortam();
        o.Parcalar.Tohumla("Sınırda", 10m, stok: 3, kritikEsik: 3);
        o.Parcalar.Tohumla("Bir üstte", 10m, stok: 4, kritikEsik: 3);

        await o.Presenter.YukleAsync();

        Assert.True(o.Gorunum.Son.Single(p => p.Ad == "Sınırda").Kritik);
        Assert.False(o.Gorunum.Son.Single(p => p.Ad == "Bir üstte").Kritik);
    }

    [Fact]
    public async Task Yukle_passesSelectedIdToView()
    {
        var o = new Ortam();

        await o.Presenter.YukleAsync(seciliId: 2);

        Assert.Equal(2, o.Gorunum.Gosterimler[^1].SeciliId);
    }

    [Fact]
    public async Task Yukle_nonManager_showsRoleMessageAndNoList()
    {
        var o = new Ortam(Resepsiyon);

        await o.Presenter.YukleAsync();

        Assert.Empty(o.Gorunum.Gosterimler);
        Assert.Equal(["Parça ve hizmet kataloğu yönetimi yalnızca Yönetici tarafından yapılır."], o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task Yeni_offersExistingTypesOnly_createsPartAndSelectsIt()
    {
        var o = new Ortam();
        o.Gorunum.Girdiler.Enqueue(["Kasa kapağı", 2, "iPhone 13", 250m, 3, 30]); // tür: Kasa (sıra: Batarya, Ekran, Kasa)

        await o.Presenter.YeniParcaAsync();

        var tur = o.Gorunum.GirdiIstekleri.Single().Alanlar.Single(a => a.Tur == AlanTuru.Secim);
        Assert.Equal(["Batarya", "Ekran", "Kasa"], tur.Secenekler);
        var yeni = o.Parcalar.Liste.Single(p => p.Ad == "Kasa kapağı");
        Assert.Equal(("Kasa", "iPhone 13", 250m, 3, 30, 0), (yeni.ParcaTuru, yeni.UyumluModelNotu, yeni.BirimFiyat, yeni.KritikStokEsigi, yeni.VarsayilanGarantiGun, yeni.StokMiktari));
        Assert.Equal(yeni.Id, o.Gorunum.Gosterimler[^1].SeciliId);
        Assert.Contains(o.Gorunum.Son, p => p.Ad == "Kasa kapağı");
    }

    [Fact]
    public async Task Yeni_blankCompatibilityNote_isStoredAsNull()
    {
        var o = new Ortam();
        o.Gorunum.Girdiler.Enqueue(["Cam", 1, "  ", 100m, 1, 0]);

        await o.Presenter.YeniParcaAsync();

        Assert.Null(o.Parcalar.Liste.Single(p => p.Ad == "Cam").UyumluModelNotu);
    }

    [Fact]
    public async Task Yeni_cancelled_createsNothing()
    {
        var o = new Ortam();

        await o.Presenter.YeniParcaAsync();

        Assert.Equal(3, o.Parcalar.Liste.Count);
        Assert.Empty(o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task Yeni_domainRuleViolation_showsMessageAndCreatesNothing()
    {
        var o = new Ortam();
        o.Gorunum.Girdiler.Enqueue(["", 0, "", 100m, 1, 0]);

        await o.Presenter.YeniParcaAsync();

        Assert.Single(o.Gorunum.Hatalar);
        Assert.Equal(3, o.Parcalar.Liste.Count);
        Assert.Empty(o.Gunluk); // beklenen kural hatası günlüğü doldurmaz
    }

    [Fact]
    public async Task Yeni_noTypesDefined_explainsInsteadOfOpeningDialog()
    {
        var o = new Ortam();
        o.Eslemeler.Liste.Clear();
        o.Parcalar.Liste.Clear();

        await o.Presenter.YeniParcaAsync();

        Assert.Equal(["Tanımlı parça türü yok."], o.Gorunum.Hatalar);
        Assert.Empty(o.Gorunum.GirdiIstekleri);
    }

    [Fact]
    public async Task Duzenle_prefillsDialogWithCurrentValues_andSavesChangesKeepingStock()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        o.Gorunum.Girdiler.Enqueue(["Pil (yeni)", 0, "A2633", 450m, 4, 120]);

        await o.Presenter.ParcaDuzenleAsync(2);

        var alanlar = o.Gorunum.GirdiIstekleri.Single().Alanlar;
        Assert.Equal(["Pil", 0, "", 400m, 2, 60], alanlar.Select(a => a.Baslangic)); // tür indeksi 0 = Batarya
        var parca = o.Parcalar.Liste.Single(p => p.Id == 2);
        Assert.Equal(("Pil (yeni)", 450m, 4, 120, 1), (parca.Ad, parca.BirimFiyat, parca.KritikStokEsigi, parca.VarsayilanGarantiGun, parca.StokMiktari));
        Assert.Equal(2, o.Gorunum.Gosterimler[^1].SeciliId);
    }

    [Fact]
    public async Task Duzenle_preselectsTheCurrentTypeOfThePart()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();

        await o.Presenter.ParcaDuzenleAsync(1); // Ekran paneli: türler Batarya, Ekran, Kasa → sıra 1

        var tur = o.Gorunum.GirdiIstekleri.Single().Alanlar.Single(a => a.Tur == AlanTuru.Secim);
        Assert.Equal(1, tur.Baslangic);
    }

    [Fact]
    public async Task Duzenle_unknownId_doesNothing()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();

        await o.Presenter.ParcaDuzenleAsync(999);

        Assert.Empty(o.Gorunum.GirdiIstekleri);
        Assert.Empty(o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task StokGirisi_addsToStockAndRefreshesList()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        o.Gorunum.Girdiler.Enqueue([4, "tedarikçi teslimi"]);

        await o.Presenter.StokGirisiAsync(2);

        Assert.Equal(5, o.Parcalar.Liste.Single(p => p.Id == 2).StokMiktari);
        Assert.False(o.Gorunum.Son.Single(p => p.Id == 2).Kritik); // 5 > eşik 2: artık kritik değil
        Assert.Equal(2, o.Gorunum.Gosterimler[^1].SeciliId);
        Assert.Contains("Pil", o.Gorunum.GirdiIstekleri.Single().Baslik);
    }

    [Fact]
    public async Task StokGirisi_zeroOrNegative_showsRuleMessageAndKeepsStock()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        o.Gorunum.Girdiler.Enqueue([0, ""]);

        await o.Presenter.StokGirisiAsync(2);

        Assert.Single(o.Gorunum.Hatalar);
        Assert.Equal(1, o.Parcalar.Liste.Single(p => p.Id == 2).StokMiktari);
    }

    [Fact]
    public async Task StokDuzeltme_negativeDifferenceReducesStock_butNeverBelowZero()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        o.Gorunum.Girdiler.Enqueue([-1, "sayım farkı"]);
        o.Gorunum.Girdiler.Enqueue([-5, "fazla"]);

        await o.Presenter.StokDuzeltmeAsync(2);
        Assert.Equal(0, o.Parcalar.Liste.Single(p => p.Id == 2).StokMiktari);

        await o.Presenter.StokDuzeltmeAsync(2);
        Assert.Equal(["Düzeltme stoğu sıfırın altına düşüremez."], o.Gorunum.Hatalar);
        Assert.Equal(0, o.Parcalar.Liste.Single(p => p.Id == 2).StokMiktari);
    }

    [Fact]
    public async Task DurumDegistir_active_asksConfirmationThenDeactivates_declineKeepsIt()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        o.Gorunum.OnayCevabi = false;

        await o.Presenter.DurumDegistirAsync(1);
        Assert.True(o.Parcalar.Liste.Single(p => p.Id == 1).Aktif);

        o.Gorunum.OnayCevabi = true;
        await o.Presenter.DurumDegistirAsync(1);

        Assert.False(o.Parcalar.Liste.Single(p => p.Id == 1).Aktif);
        Assert.Equal(2, o.Gorunum.Onaylar.Count);
        Assert.DoesNotContain(o.Gorunum.Son, p => p.Id == 1); // pasifler varsayılan olarak gizli
    }

    [Fact]
    public async Task DurumDegistir_passive_activatesWithoutAskingConfirmation()
    {
        var o = new Ortam();
        o.Gorunum.PasifleriGoster = true;
        await o.Presenter.YukleAsync();

        await o.Presenter.DurumDegistirAsync(3);

        Assert.True(o.Parcalar.Liste.Single(p => p.Id == 3).Aktif);
        Assert.Empty(o.Gorunum.Onaylar);
    }

    [Fact]
    public async Task Command_whileAnotherIsRunning_isIgnored()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        Task? ikinci = null;
        o.Gorunum.GirdiSirasinda = () => ikinci ??= o.Presenter.YeniParcaAsync(); // çift tıklama: ilk pencere açıkken ikinci komut

        await o.Presenter.YeniParcaAsync();
        await ikinci!;

        Assert.Single(o.Gorunum.GirdiIstekleri);
    }

    [Fact]
    public async Task Command_togglesBusyAroundExecution()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        o.Gorunum.MesgulDegerleri.Clear();

        await o.Presenter.YeniParcaAsync();

        Assert.Equal([true, false], o.Gorunum.MesgulDegerleri);
    }
}
