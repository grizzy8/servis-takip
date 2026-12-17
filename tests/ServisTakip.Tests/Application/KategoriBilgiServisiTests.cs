using ServisTakip.Application.Ai;

namespace ServisTakip.Tests.Application;

/// <summary>A1: tahmini süre ve olası parça türleri modelden değil, kategoriden sabit tablolarla gelir.</summary>
public class KategoriBilgiServisiTests
{
    private readonly SahteKategoriKatalogu _kategoriler = new();
    private readonly SahteKategoriParcaEslemeleri _eslemeler = new();

    private KategoriBilgiServisi Servis() => new(_kategoriler, _eslemeler);

    [Fact]
    public async Task Listele_returnsCategoriesOrderedByNameWithHoursAndPartTypes()
    {
        var ekran = _kategoriler.Tohumla("Ekran", 3);
        var batarya = _kategoriler.Tohumla("Batarya", 1);
        _eslemeler.Tohumla(ekran.Id, "LCD");
        _eslemeler.Tohumla(ekran.Id, "Cam");
        _eslemeler.Tohumla(batarya.Id, "Pil");

        var sonuc = await Servis().ListeleAsync();

        Assert.Equal(["Batarya", "Ekran"], sonuc.Select(k => k.Ad));
        Assert.Equal(1, sonuc[0].TahminiSureSaat);
        Assert.Equal(["Pil"], sonuc[0].ParcaTurleri);
        Assert.Equal(3, sonuc[1].TahminiSureSaat);
        Assert.Equal(["Cam", "LCD"], sonuc[1].ParcaTurleri);
    }

    [Fact]
    public async Task Listele_includesPassiveCategoriesFlaggedSoOldApprovalsStillShowTheirName()
    {
        _kategoriler.Tohumla("Eski", aktif: false);
        _kategoriler.Tohumla("Yeni");

        var sonuc = await Servis().ListeleAsync();

        Assert.Equal([("Eski", false), ("Yeni", true)], sonuc.Select(k => (k.Ad, k.Aktif)));
    }

    [Fact]
    public async Task Listele_categoryWithoutMappingHasEmptyPartTypes()
    {
        _kategoriler.Tohumla("Yazılım");

        var sonuc = await Servis().ListeleAsync();

        Assert.Empty(Assert.Single(sonuc).ParcaTurleri);
    }

    [Fact]
    public async Task Listele_ignoresMappingsOfOtherCategories()
    {
        var a = _kategoriler.Tohumla("A");
        var b = _kategoriler.Tohumla("B");
        _eslemeler.Tohumla(b.Id, "Pil");

        var sonuc = await Servis().ListeleAsync();

        Assert.Empty(sonuc.Single(k => k.Id == a.Id).ParcaTurleri);
        Assert.Equal(["Pil"], sonuc.Single(k => k.Id == b.Id).ParcaTurleri);
    }
}
