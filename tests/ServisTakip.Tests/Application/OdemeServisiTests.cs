using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application;

public class OdemeServisiTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Oturum Teknisyen7 = new(7, "tek7", "T7", Rol.Teknisyen);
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
        public Ortam(decimal mevcutOdenen = 0m, bool kapali = false)
        {
            IsEmri = IsEmri.Ac("2026-000001", 10, 5, "Ekran", true, true, 0m, false, Simdi.AddDays(-3));
            IdAta(IsEmri, 100);

            var odemeler = new List<Odeme>();
            if (mevcutOdenen > 0)
            {
                odemeler.Add(Odeme.Olustur(IsEmri, OdemeTuru.Kapora, OdemeYontemi.Nakit, mevcutOdenen, 5, Simdi.AddDays(-2), 0m));
            }

            if (kapali)
            {
                IsEmri.DurumDegistir(IsEmriDurumu.Iptal, Rol.Yonetici, 1, Simdi.AddDays(-1), "test");
            }

            Kayitlar = new SahteKayitlar();
            Calistirici = new SahteCalistirici(new KilitliIsEmri(IsEmri, [], [], odemeler, Kayitlar));
            Servis = new OdemeServisi(Calistirici, new SabitZaman(Simdi));
        }

        public IsEmri IsEmri { get; }
        public SahteKayitlar Kayitlar { get; }
        public SahteCalistirici Calistirici { get; }
        public OdemeServisi Servis { get; }
    }

    [Theory]
    [InlineData(OdemeTuru.Kapora)]
    [InlineData(OdemeTuru.Nihai)]
    public async Task OdemeEkle_receptionOrManager_recordsPaymentWithNowAndUser(OdemeTuru tur)
    {
        var o = new Ortam();

        var odeme = await o.Servis.OdemeEkleAsync(100, tur, OdemeYontemi.Kart, 250m, Resepsiyon, "Kart slip 123");

        Assert.Same(odeme, Assert.Single(o.Kayitlar.EklenenOdemeler));
        Assert.Equal((tur, OdemeYontemi.Kart, 250m, 5, Simdi), (odeme.Tur, odeme.Yontem, odeme.Tutar, odeme.KullaniciId, odeme.Tarih));
        Assert.Equal("Kart slip 123", odeme.Not);
        Assert.Equal(100, odeme.IsEmriId);
    }

    [Fact]
    public async Task OdemeEkle_technician_isRefused()
    {
        var o = new Ortam();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.OdemeEkleAsync(100, OdemeTuru.Kapora, OdemeYontemi.Nakit, 100m, Teknisyen7));

        Assert.Contains("Resepsiyon veya Yönetici", hata.Message);
        Assert.Equal(0, o.Calistirici.CagriSayisi);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task OdemeEkle_nonPositiveAmount_isRejected(int tutar)
    {
        var o = new Ortam();

        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.OdemeEkleAsync(100, OdemeTuru.Nihai, OdemeYontemi.Nakit, tutar, Resepsiyon));

        Assert.Empty(o.Kayitlar.EklenenOdemeler);
    }

    [Fact]
    public async Task OdemeEkle_refundWithinNetPaid_isAllowed()
    {
        var o = new Ortam(mevcutOdenen: 500m);

        var iade = await o.Servis.OdemeEkleAsync(100, OdemeTuru.Iade, OdemeYontemi.Nakit, 500m, Resepsiyon);

        Assert.Equal(OdemeTuru.Iade, iade.Tur);
    }

    [Fact]
    public async Task OdemeEkle_refundOverNetPaid_isRejected()
    {
        var o = new Ortam(mevcutOdenen: 500m);

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.OdemeEkleAsync(100, OdemeTuru.Iade, OdemeYontemi.Nakit, 500.01m, Resepsiyon));

        Assert.Contains("net ödemeyi aşamaz", hata.Message);
        Assert.Empty(o.Kayitlar.EklenenOdemeler);
    }

    [Fact]
    public async Task OdemeEkle_refundWithNothingPaid_isRejected()
    {
        var o = new Ortam();

        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.OdemeEkleAsync(100, OdemeTuru.Iade, OdemeYontemi.Nakit, 1m, Yonetici));
    }

    [Fact]
    public async Task OdemeEkle_closedOrder_isNotBlockedByClosureLock()
    {
        var o = new Ortam(mevcutOdenen: 300m, kapali: true);

        var iade = await o.Servis.OdemeEkleAsync(100, OdemeTuru.Iade, OdemeYontemi.Nakit, 300m, Resepsiyon);

        Assert.Equal(300m, iade.Tutar);
        Assert.Empty(o.IsEmri.KilitMudahaleleri);
    }

    [Fact]
    public async Task OdemeEkle_unknownOrder_throws()
    {
        var o = new Ortam();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.OdemeEkleAsync(404, OdemeTuru.Kapora, OdemeYontemi.Nakit, 100m, Resepsiyon));

        Assert.Contains("bulunamadı", hata.Message);
    }
}
