using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Sunum;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Enums;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application.Sunum;

/// <summary>Hizmet kalemi yönetimi sayfası (H1, H3).</summary>
public class HizmetSayfasiPresenterTests
{
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);
    private static readonly Oturum Teknisyen = new(2, "tek", "T", Rol.Teknisyen);

    private sealed class Ortam
    {
        public SahteHizmetGorunumu Gorunum { get; } = new();
        public SahteHizmetKatalogu Hizmetler { get; } = new();
        public HizmetSayfasiPresenter Presenter { get; }

        public Ortam(Oturum? oturum = null)
        {
            Hizmetler.Tohumla("İşçilik", 250m, 30);
            Hizmetler.Tohumla("Yazılım yükleme", 100m, 0);
            Hizmetler.Tohumla("Eski hizmet", 10m, aktif: false);
            var katalog = new KatalogServisi(new SahteParcaKatalogu(), Hizmetler, new SahteKategoriParcaEslemeleri(), new SabitZaman(new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc)));
            Presenter = new HizmetSayfasiPresenter(Gorunum, katalog, oturum ?? Yonetici);
        }
    }

    [Fact]
    public async Task Yukle_default_showsActiveServicesOrderedByName()
    {
        var o = new Ortam();

        await o.Presenter.YukleAsync();

        Assert.Equal(["İşçilik", "Yazılım yükleme"], o.Gorunum.Son.Select(h => h.Ad));
        var iscilik = o.Gorunum.Son.Single(h => h.Ad == "İşçilik");
        Assert.Equal((250m, 30, true), (iscilik.VarsayilanUcret, iscilik.GarantiGun, iscilik.Aktif));
    }

    [Fact]
    public async Task Yukle_showPassive_includesPassiveServices()
    {
        var o = new Ortam();
        o.Gorunum.PasifleriGoster = true;

        await o.Presenter.YukleAsync();

        Assert.Equal(3, o.Gorunum.Son.Count);
        Assert.False(o.Gorunum.Son.Single(h => h.Ad == "Eski hizmet").Aktif);
    }

    [Fact]
    public async Task Yukle_nonManager_showsRoleMessage()
    {
        var o = new Ortam(Teknisyen);

        await o.Presenter.YukleAsync();

        Assert.Empty(o.Gorunum.Gosterimler);
        Assert.Single(o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task Yeni_createsActiveServiceAndSelectsIt()
    {
        var o = new Ortam();
        o.Gorunum.Girdiler.Enqueue(["Anakart onarımı", 800m, 90]);

        await o.Presenter.YeniHizmetAsync();

        var yeni = o.Hizmetler.Liste.Single(h => h.Ad == "Anakart onarımı");
        Assert.Equal((800m, 90, true), (yeni.VarsayilanUcret, yeni.VarsayilanGarantiGun, yeni.Aktif));
        Assert.Equal(yeni.Id, o.Gorunum.Gosterimler[^1].SeciliId);
    }

    [Fact]
    public async Task Yeni_cancelledOrInvalid_createsNothing()
    {
        var o = new Ortam();

        await o.Presenter.YeniHizmetAsync(); // vazgeç
        o.Gorunum.Girdiler.Enqueue(["", 100m, 0]);
        await o.Presenter.YeniHizmetAsync(); // boş ad

        Assert.Equal(3, o.Hizmetler.Liste.Count);
        Assert.Single(o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task Duzenle_prefillsAndUpdates()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        o.Gorunum.Girdiler.Enqueue(["İşçilik (saatlik)", 300m, 45]);

        await o.Presenter.HizmetDuzenleAsync(1);

        Assert.Equal(["İşçilik", 250m, 30], o.Gorunum.GirdiIstekleri.Single().Alanlar.Select(a => a.Baslangic));
        var h = o.Hizmetler.Liste.Single(x => x.Id == 1);
        Assert.Equal(("İşçilik (saatlik)", 300m, 45), (h.Ad, h.VarsayilanUcret, h.VarsayilanGarantiGun));
    }

    [Fact]
    public async Task Duzenle_unknownId_doesNothing()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();

        await o.Presenter.HizmetDuzenleAsync(99);

        Assert.Empty(o.Gorunum.GirdiIstekleri);
    }

    [Fact]
    public async Task DurumDegistir_activeAsksConfirmation_passiveActivatesDirectly()
    {
        var o = new Ortam();
        o.Gorunum.PasifleriGoster = true;
        await o.Presenter.YukleAsync();

        o.Gorunum.OnayCevabi = false;
        await o.Presenter.DurumDegistirAsync(1);
        Assert.True(o.Hizmetler.Liste.Single(h => h.Id == 1).Aktif);

        o.Gorunum.OnayCevabi = true;
        await o.Presenter.DurumDegistirAsync(1);
        Assert.False(o.Hizmetler.Liste.Single(h => h.Id == 1).Aktif);

        o.Gorunum.Onaylar.Clear();
        await o.Presenter.DurumDegistirAsync(3);
        Assert.True(o.Hizmetler.Liste.Single(h => h.Id == 3).Aktif);
        Assert.Empty(o.Gorunum.Onaylar);
    }

    [Fact]
    public async Task Command_whileAnotherIsRunning_isIgnored()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        Task? ikinci = null;
        o.Gorunum.GirdiSirasinda = () => ikinci ??= o.Presenter.YeniHizmetAsync();

        await o.Presenter.YeniHizmetAsync();
        await ikinci!;

        Assert.Single(o.Gorunum.GirdiIstekleri);
    }
}
