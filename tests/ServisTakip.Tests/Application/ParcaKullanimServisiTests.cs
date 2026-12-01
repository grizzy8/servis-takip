using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application;

public class ParcaKullanimServisiTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Oturum Teknisyen7 = new(7, "tek7", "T7", Rol.Teknisyen);
    private static readonly Oturum Teknisyen8 = new(8, "tek8", "T8", Rol.Teknisyen);
    private static readonly Oturum Resepsiyon = new(5, "resp", "R", Rol.Resepsiyon);
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);

    private sealed class SahteKayitlar(Dictionary<int, (Parca Parca, int Stok)> parcalar) : IKilitliKayitlar
    {
        public Dictionary<int, int> Stoklar { get; } = parcalar.ToDictionary(p => p.Key, p => p.Value.Stok);
        public List<KullanilanParca> Eklenen { get; } = [];
        public List<KullanilanParca> Kaldirilan { get; } = [];
        public List<StokHareketi> Hareketler { get; } = [];

        public Parca? ParcaKilitleVeGetir(int parcaId) => parcalar.TryGetValue(parcaId, out var p) ? p.Parca : null;

        public bool StokDus(int parcaId, int adet)
        {
            if (Stoklar[parcaId] < adet) { return false; }
            Stoklar[parcaId] -= adet;
            return true;
        }

        public void StokArttir(int parcaId, int adet) => Stoklar[parcaId] += adet;
        public void Ekle(KullanilanParca satir) => Eklenen.Add(satir);
        public void Ekle(StokHareketi hareket) => Hareketler.Add(hareket);
        public void Kaldir(KullanilanParca satir) => Kaldirilan.Add(satir);
    }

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
        public Ortam(int stok = 5, bool kapali = false, bool parcaAktif = true, bool mevcutSatir = false)
        {
            IsEmri = IsEmri.Ac("2026-000001", 10, 5, "Ekran", true, true, 0m, false, Simdi.AddDays(-3));
            IdAta(IsEmri, 100);
            IsEmri.TeknisyenAta(7);

            Parca = new Parca("Ekran Paneli", "Ekran", 1000m, 2, 90);
            IdAta(Parca, 50);
            if (!parcaAktif) { Parca.Pasiflestir(); }

            var satirlar = new List<KullanilanParca>();
            if (mevcutSatir)
            {
                var satir = KullanilanParca.Ekle(IsEmri, Parca, 2, Simdi.AddDays(-2));
                IdAta(satir, 900);
                satirlar.Add(satir);
            }

            if (kapali)
            {
                IsEmri.DurumDegistir(IsEmriDurumu.Iptal, Rol.Yonetici, 1, Simdi.AddDays(-1), "test");
            }

            Kayitlar = new SahteKayitlar(new() { [50] = (Parca, stok) });
            Calistirici = new SahteCalistirici(new KilitliIsEmri(IsEmri, satirlar, [], [], Kayitlar));
            Servis = new ParcaKullanimServisi(Calistirici, new SabitZaman(Simdi));
        }

        public IsEmri IsEmri { get; }
        public Parca Parca { get; }
        public SahteKayitlar Kayitlar { get; }
        public SahteCalistirici Calistirici { get; }
        public ParcaKullanimServisi Servis { get; }
    }

    [Fact]
    public async Task ParcaEkle_technicianOnOwnOrder_snapshotsPriceDecrementsStockAndLogsMovement()
    {
        var o = new Ortam(stok: 5);

        var satir = await o.Servis.ParcaEkleAsync(100, 50, 2, Teknisyen7);

        Assert.Equal(3, o.Kayitlar.Stoklar[50]);
        Assert.Same(satir, Assert.Single(o.Kayitlar.Eklenen));
        Assert.Equal(1000m, satir.BirimFiyat);
        Assert.Equal(90, satir.GarantiGun);
        Assert.Equal(2, satir.Adet);
        var hareket = Assert.Single(o.Kayitlar.Hareketler);
        Assert.Equal(StokHareketTuru.IsEmriKullanim, hareket.Tur);
        Assert.Equal(-2, hareket.Miktar);
        Assert.Equal(100, hareket.IsEmriId);
        Assert.Equal(7, hareket.KullaniciId);
    }

    [Fact]
    public async Task ParcaEkle_exactlyAllStock_isAllowedAndLeavesZero()
    {
        var o = new Ortam(stok: 2);

        await o.Servis.ParcaEkleAsync(100, 50, 2, Teknisyen7);

        Assert.Equal(0, o.Kayitlar.Stoklar[50]);
    }

    [Fact]
    public async Task ParcaEkle_insufficientStock_throwsWithPartWaitingHintAndChangesNothing()
    {
        var o = new Ortam(stok: 1);

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ParcaEkleAsync(100, 50, 2, Teknisyen7));

        Assert.Contains("Stok yetersiz", hata.Message);
        Assert.Contains("Parça Bekliyor", hata.Message);
        Assert.Equal(1, o.Kayitlar.Stoklar[50]);
        Assert.Empty(o.Kayitlar.Eklenen);
        Assert.Empty(o.Kayitlar.Hareketler);
    }

    [Fact]
    public async Task ParcaEkle_technicianOnSomeoneElsesOrder_isRefusedBeforeTouchingStock()
    {
        var o = new Ortam();

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ParcaEkleAsync(100, 50, 1, Teknisyen8));

        Assert.Equal(5, o.Kayitlar.Stoklar[50]);
        Assert.Empty(o.Kayitlar.Hareketler);
    }

    [Fact]
    public async Task ParcaEkle_receptionist_isRefusedWithClearMessage()
    {
        var o = new Ortam();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ParcaEkleAsync(100, 50, 1, Resepsiyon));

        Assert.Contains("Teknisyen veya Yönetici", hata.Message);
        Assert.Equal(0, o.Calistirici.CagriSayisi);
    }

    [Fact]
    public async Task ParcaEkle_manager_canAddOnAnyOrder()
    {
        var o = new Ortam();

        var satir = await o.Servis.ParcaEkleAsync(100, 50, 1, Yonetici);

        Assert.Equal(1, satir.Adet);
        Assert.Equal(4, o.Kayitlar.Stoklar[50]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task ParcaEkle_nonPositiveQuantity_isRejected(int adet)
    {
        var o = new Ortam();

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ParcaEkleAsync(100, 50, adet, Teknisyen7));

        Assert.Equal(5, o.Kayitlar.Stoklar[50]);
    }

    [Fact]
    public async Task ParcaEkle_inactiveOrUnknownPart_isRejected()
    {
        var pasif = new Ortam(parcaAktif: false);
        var normal = new Ortam();

        await Assert.ThrowsAsync<DomainKuraliException>(() => pasif.Servis.ParcaEkleAsync(100, 50, 1, Teknisyen7));
        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => normal.Servis.ParcaEkleAsync(100, 999, 1, Teknisyen7));

        Assert.Contains("Parça bulunamadı", hata.Message);
        Assert.Equal(5, pasif.Kayitlar.Stoklar[50]);
    }

    [Fact]
    public async Task ParcaEkle_closedOrder_technicianIsBlockedByClosureLock()
    {
        var o = new Ortam(kapali: true);
        o.IsEmri.TeknisyenAta(7);

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ParcaEkleAsync(100, 50, 1, Teknisyen7));

        Assert.Contains("kilitli", hata.Message);
        Assert.Equal(5, o.Kayitlar.Stoklar[50]);
    }

    [Fact]
    public async Task ParcaEkle_closedOrder_managerNeedsReason_thenSucceedsWithAuditRecord()
    {
        var o = new Ortam(kapali: true);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ParcaEkleAsync(100, 50, 1, Yonetici));
        Assert.Empty(o.IsEmri.KilitMudahaleleri);

        await o.Servis.ParcaEkleAsync(100, 50, 1, Yonetici, kilitNedeni: "Müşteri ek parça istedi");

        var mudahale = Assert.Single(o.IsEmri.KilitMudahaleleri);
        Assert.Equal("Müşteri ek parça istedi", mudahale.Neden);
        Assert.Equal(4, o.Kayitlar.Stoklar[50]);
    }

    [Fact]
    public async Task ParcaKaldir_returnsStockLogsReversalAndRemovesLine()
    {
        var o = new Ortam(stok: 3, mevcutSatir: true);

        await o.Servis.ParcaKaldirAsync(100, 900, Teknisyen7);

        Assert.Equal(5, o.Kayitlar.Stoklar[50]);
        Assert.Equal(900, Assert.Single(o.Kayitlar.Kaldirilan).Id);
        var hareket = Assert.Single(o.Kayitlar.Hareketler);
        Assert.Equal(StokHareketTuru.IsEmriGeriAlma, hareket.Tur);
        Assert.Equal(2, hareket.Miktar);
    }

    [Fact]
    public async Task ParcaKaldir_lineNotOnThisOrder_isRejected()
    {
        var o = new Ortam(mevcutSatir: true);

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ParcaKaldirAsync(100, 12345, Teknisyen7));

        Assert.Contains("bulunamadı", hata.Message);
        Assert.Empty(o.Kayitlar.Hareketler);
    }

    [Fact]
    public async Task ParcaKaldir_technicianOnOtherOrder_andReceptionist_areRefused()
    {
        var o = new Ortam(mevcutSatir: true);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ParcaKaldirAsync(100, 900, Teknisyen8));
        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ParcaKaldirAsync(100, 900, Resepsiyon));

        Assert.Empty(o.Kayitlar.Kaldirilan);
    }

    [Fact]
    public async Task ParcaKaldir_closedOrder_needsManagerWithReason_andLogsAudit()
    {
        var o = new Ortam(stok: 3, kapali: false, mevcutSatir: true);
        o.IsEmri.DurumDegistir(IsEmriDurumu.Iptal, Rol.Yonetici, 1, Simdi, "test");

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ParcaKaldirAsync(100, 900, Teknisyen7));
        await o.Servis.ParcaKaldirAsync(100, 900, Yonetici, kilitNedeni: "Yanlış parça girilmişti");

        Assert.Equal(5, o.Kayitlar.Stoklar[50]);
        Assert.Contains("Parça kaldırıldı", Assert.Single(o.IsEmri.KilitMudahaleleri).Islem);
    }
}
