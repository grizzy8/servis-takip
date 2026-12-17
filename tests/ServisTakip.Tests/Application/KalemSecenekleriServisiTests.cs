using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Tests.Application;

public class KalemSecenekleriServisiTests
{
    private static readonly Oturum Teknisyen = new(7, "tek", "T", Rol.Teknisyen);
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);
    private static readonly Oturum Resepsiyon = new(5, "resp", "R", Rol.Resepsiyon);

    private static (KalemSecenekleriServisi Servis, SahteParcaKatalogu Parcalar, SahteHizmetKatalogu Hizmetler) Kur()
    {
        var p = new SahteParcaKatalogu();
        var h = new SahteHizmetKatalogu();
        return (new KalemSecenekleriServisi(p, h), p, h);
    }

    [Fact]
    public async Task Parcalar_returnsOnlyActiveOrderedByNameWithStockAndPrice()
    {
        var (servis, parcalar, _) = Kur();
        parcalar.Tohumla("Pil", 300m, stok: 2, garantiGun: 60);
        parcalar.Tohumla("Ekran", 1000m, stok: 5);
        parcalar.Tohumla("Eski kasa", 50m, stok: 1, aktif: false);

        var liste = await servis.ParcalarAsync(Teknisyen);

        Assert.Equal(["Ekran", "Pil"], liste.Select(p => p.Ad));
        Assert.Equal((5, 1000m, 90), (liste[0].Stok, liste[0].BirimFiyat, liste[0].GarantiGun));
    }

    [Fact]
    public async Task Hizmetler_returnsOnlyActiveOrderedByNameWithDefaults()
    {
        var (servis, _, hizmetler) = Kur();
        hizmetler.Tohumla("Yazılım", 150m, 15);
        hizmetler.Tohumla("Temizlik", 100m, 0);
        hizmetler.Tohumla("Eski", 10m, aktif: false);

        var liste = await servis.HizmetlerAsync(Yonetici);

        Assert.Equal(["Temizlik", "Yazılım"], liste.Select(h => h.Ad));
        Assert.Equal((150m, 15), (liste[1].VarsayilanUcret, liste[1].GarantiGun));
    }

    [Fact]
    public async Task Receptionist_cannotListCatalogForAddingItems()
    {
        var (servis, _, _) = Kur();

        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.ParcalarAsync(Resepsiyon));
        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.HizmetlerAsync(Resepsiyon));
    }
}
