using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application;

public class HizmetKullanimServisiTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Oturum Teknisyen7 = new(7, "tek7", "T7", Rol.Teknisyen);
    private static readonly Oturum Teknisyen8 = new(8, "tek8", "T8", Rol.Teknisyen);
    private static readonly Oturum Resepsiyon = new(5, "resp", "R", Rol.Resepsiyon);
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);

    private sealed class SahteCalistirici(KilitliIsEmri kayit) : IKilitliIsEmriCalistirici
    {
        public int CagriSayisi { get; private set; }

        public Task<T> CalistirAsync<T>(int isEmriId, Func<KilitliIsEmri, T> islem, CancellationToken ct = default)
        {
            CagriSayisi++;
            return kayit.IsEmri.Id == isEmriId
                ? Task.FromResult(islem(kayit))
                : throw new DomainKuraliException("İş emri bulunamadı.");
        }
    }

    private sealed class Ortam
    {
        public Ortam(bool kapali = false, bool hizmetAktif = true, bool mevcutSatir = false)
        {
            IsEmri = IsEmri.Ac("2026-000001", 10, 5, "Ekran", true, true, 0m, false, Simdi.AddDays(-3));
            IdAta(IsEmri, 100);
            IsEmri.TeknisyenAta(7);

            Hizmet = new HizmetKalemi("Ekran değişimi işçiliği", 300m, 30);
            IdAta(Hizmet, 60);
            if (!hizmetAktif) { Hizmet.Pasiflestir(); }

            var satirlar = new List<IsEmriHizmeti>();
            if (mevcutSatir)
            {
                var satir = IsEmriHizmeti.Ekle(IsEmri, Hizmet, Simdi.AddDays(-2));
                IdAta(satir, 800);
                satirlar.Add(satir);
                Satir = satir;
            }

            if (kapali)
            {
                IsEmri.DurumDegistir(IsEmriDurumu.Iptal, Rol.Yonetici, 1, Simdi.AddDays(-1), "test");
            }

            Kayitlar = new SahteKayitlar(hizmetler: new() { [60] = Hizmet });
            Calistirici = new SahteCalistirici(new KilitliIsEmri(IsEmri, [], satirlar, [], Kayitlar));
            Servis = new HizmetKullanimServisi(Calistirici, new SabitZaman(Simdi));
        }

        public IsEmri IsEmri { get; }
        public HizmetKalemi Hizmet { get; }
        public IsEmriHizmeti? Satir { get; }
        public SahteKayitlar Kayitlar { get; }
        public SahteCalistirici Calistirici { get; }
        public HizmetKullanimServisi Servis { get; }
    }

    [Fact]
    public async Task HizmetEkle_technicianOnOwnOrder_usesCatalogPriceAndCopiesWarranty()
    {
        var o = new Ortam();

        var satir = await o.Servis.HizmetEkleAsync(100, 60, Teknisyen7);

        Assert.Same(satir, Assert.Single(o.Kayitlar.EklenenHizmetler));
        Assert.Equal(300m, satir.Ucret);
        Assert.Equal(30, satir.GarantiGun);
        Assert.Equal(Simdi, satir.EklenmeTarihi);
    }

    [Fact]
    public async Task HizmetEkle_withExplicitPrice_overridesCatalogPrice()
    {
        var o = new Ortam();

        var satir = await o.Servis.HizmetEkleAsync(100, 60, Teknisyen7, ucret: 450m);

        Assert.Equal(450m, satir.Ucret);
    }

    [Fact]
    public async Task HizmetEkle_negativePrice_isRejected()
    {
        var o = new Ortam();

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.HizmetEkleAsync(100, 60, Teknisyen7, ucret: -1m));

        Assert.Empty(o.Kayitlar.EklenenHizmetler);
    }

    [Fact]
    public async Task HizmetEkle_receptionistAndOtherTechnician_areRefused()
    {
        var o = new Ortam();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.HizmetEkleAsync(100, 60, Resepsiyon));
        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.HizmetEkleAsync(100, 60, Teknisyen8));

        Assert.Contains("Teknisyen veya Yönetici", hata.Message);
        Assert.Empty(o.Kayitlar.EklenenHizmetler);
    }

    [Fact]
    public async Task HizmetEkle_unknownOrInactiveService_isRejected()
    {
        var pasif = new Ortam(hizmetAktif: false);
        var normal = new Ortam();

        await Assert.ThrowsAsync<DomainKuraliException>(() => pasif.Servis.HizmetEkleAsync(100, 60, Teknisyen7));
        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => normal.Servis.HizmetEkleAsync(100, 999, Teknisyen7));

        Assert.Contains("Hizmet kalemi bulunamadı", hata.Message);
    }

    [Fact]
    public async Task HizmetEkle_closedOrder_technicianBlocked_managerNeedsReason()
    {
        var o = new Ortam(kapali: true);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.HizmetEkleAsync(100, 60, Teknisyen7));
        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.HizmetEkleAsync(100, 60, Yonetici));
        Assert.Empty(o.IsEmri.KilitMudahaleleri);

        await o.Servis.HizmetEkleAsync(100, 60, Yonetici, kilitNedeni: "Unutulan işçilik");

        Assert.Equal("Unutulan işçilik", Assert.Single(o.IsEmri.KilitMudahaleleri).Neden);
        Assert.Single(o.Kayitlar.EklenenHizmetler);
    }

    [Fact]
    public async Task HizmetUcretiDegistir_updatesPriceOnTheOrderLineOnly()
    {
        var o = new Ortam(mevcutSatir: true);

        await o.Servis.HizmetUcretiDegistirAsync(100, 800, 275m, Teknisyen7);

        Assert.Equal(275m, o.Satir!.Ucret);
        Assert.Equal(300m, o.Hizmet.VarsayilanUcret);
    }

    [Fact]
    public async Task HizmetUcretiDegistir_negative_orUnknownLine_isRejected()
    {
        var o = new Ortam(mevcutSatir: true);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.HizmetUcretiDegistirAsync(100, 800, -5m, Teknisyen7));
        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.HizmetUcretiDegistirAsync(100, 12345, 10m, Teknisyen7));

        Assert.Equal(300m, o.Satir!.Ucret);
        Assert.Contains("bulunamadı", hata.Message);
    }

    [Fact]
    public async Task HizmetUcretiDegistir_closedOrder_needsManagerWithReason()
    {
        var o = new Ortam(mevcutSatir: true);
        o.IsEmri.DurumDegistir(IsEmriDurumu.Iptal, Rol.Yonetici, 1, Simdi, "test");

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.HizmetUcretiDegistirAsync(100, 800, 100m, Teknisyen7));
        await o.Servis.HizmetUcretiDegistirAsync(100, 800, 100m, Yonetici, kilitNedeni: "Müşteriye indirim");

        Assert.Equal(100m, o.Satir!.Ucret);
        Assert.Contains("ücreti", Assert.Single(o.IsEmri.KilitMudahaleleri).Islem);
    }

    [Fact]
    public async Task HizmetKaldir_removesLine_andClosedOrderNeedsManagerReason()
    {
        var o = new Ortam(mevcutSatir: true);

        await o.Servis.HizmetKaldirAsync(100, 800, Teknisyen7);
        Assert.Equal(800, Assert.Single(o.Kayitlar.KaldirilanHizmetler).Id);

        var kapali = new Ortam(mevcutSatir: true);
        kapali.IsEmri.DurumDegistir(IsEmriDurumu.Iptal, Rol.Yonetici, 1, Simdi, "test");
        await Assert.ThrowsAsync<DomainKuraliException>(() => kapali.Servis.HizmetKaldirAsync(100, 800, Teknisyen7));
        await kapali.Servis.HizmetKaldirAsync(100, 800, Yonetici, kilitNedeni: "Yanlış hizmet");

        Assert.Contains("Hizmet kaldırıldı", Assert.Single(kapali.IsEmri.KilitMudahaleleri).Islem);
    }
}
