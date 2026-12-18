using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application;

public class IsEmriIslemServisiTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private sealed class SahteCalistirici(KilitliIsEmri? kayit) : IKilitliIsEmriCalistirici
    {
        public int CagriSayisi { get; private set; }

        public Task<T> CalistirAsync<T>(int isEmriId, Func<KilitliIsEmri, T> islem, CancellationToken ct = default)
        {
            CagriSayisi++;
            if (kayit is null || kayit.IsEmri.Id != isEmriId)
            {
                throw new DomainKuraliException("İş emri bulunamadı.");
            }

            return Task.FromResult(islem(kayit));
        }
    }

    private sealed class SahteKullaniciDeposu(params Kullanici[] liste) : IKullaniciDeposu
    {
        public Task<Kullanici?> IdIleBulAsync(int id, CancellationToken ct = default) => Task.FromResult(liste.FirstOrDefault(k => k.Id == id));
        public Task<Kullanici?> KullaniciAdiylaBulAsync(string ad, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static Kullanici Kisi(int id, string ad, Rol rol, bool aktif = true)
    {
        var k = new Kullanici(ad, "hash", ad, rol);
        IdAta(k, id);
        if (!aktif) { k.Pasiflestir(); }
        return k;
    }

    private static readonly Oturum Resepsiyon = new(5, "resepsiyon", "R", Rol.Resepsiyon);
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);
    private static readonly Oturum Teknisyen7 = new(7, "tek7", "T7", Rol.Teknisyen);

    private sealed class Ortam
    {
        public Ortam(decimal parcaTutari = 1000m, decimal odenen = 0m)
        {
            IsEmri = IsEmri.Ac("2026-000001", 10, 5, "Ekran", true, true, 0m, false, Simdi.AddDays(-3));
            IdAta(IsEmri, 100);
            IsEmri.TeknisyenAta(7);

            var parcalar = new List<KullanilanParca>();
            if (parcaTutari > 0)
            {
                var parca = new Parca("Ekran", "Ekran", parcaTutari, 1, 90);
                parcalar.Add(KullanilanParca.Ekle(IsEmri, parca, 1, Simdi.AddDays(-2)));
            }

            var odemeler = new List<Odeme>();
            if (odenen > 0)
            {
                odemeler.Add(Odeme.Olustur(IsEmri, OdemeTuru.Nihai, OdemeYontemi.Nakit, odenen, 5, Simdi.AddDays(-1), 0m));
            }

            Calistirici = new SahteCalistirici(new KilitliIsEmri(IsEmri, parcalar, [], odemeler));
            Zaman = new SabitZaman(Simdi);
            Kullanicilar = new SahteKullaniciDeposu(Kisi(7, "tek7", Rol.Teknisyen), Kisi(8, "tek8", Rol.Teknisyen), Kisi(9, "pasif", Rol.Teknisyen, aktif: false), Kisi(6, "resp", Rol.Resepsiyon));
            Servis = new IsEmriIslemServisi(Calistirici, Kullanicilar, Zaman);
        }

        public IsEmri IsEmri { get; }
        public SahteCalistirici Calistirici { get; }
        public SabitZaman Zaman { get; }
        public SahteKullaniciDeposu Kullanicilar { get; }
        public IsEmriIslemServisi Servis { get; }

        public void HazirYap() =>
            IsEmri.DurumDegistir(IsEmriDurumu.Hazir, Rol.Yonetici, 1, Simdi.AddDays(-1), "test");
    }

    [Theory]
    [InlineData(5, Rol.Resepsiyon)]
    [InlineData(1, Rol.Yonetici)]
    public async Task TeknisyenAta_receptionOrManager_assignsActiveTechnician(int yapanId, Rol rol)
    {
        var o = new Ortam();

        var sonuc = await o.Servis.TeknisyenAtaAsync(100, 8, new Oturum(yapanId, "x", "X", rol));

        Assert.Equal(8, sonuc.TeknisyenId);
    }

    [Fact]
    public async Task TeknisyenAta_technicianCannotAssign()
    {
        var o = new Ortam();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.TeknisyenAtaAsync(100, 8, Teknisyen7));

        Assert.Contains("Resepsiyon veya Yönetici", hata.Message);
        Assert.Equal(7, o.IsEmri.TeknisyenId);
        Assert.Equal(0, o.Calistirici.CagriSayisi);
    }

    [Theory]
    [InlineData(99, "bulunamadı")]
    [InlineData(6, "Teknisyen rolünde")]
    [InlineData(9, "Pasif kullanıcı")]
    public async Task TeknisyenAta_unknownNonTechnicianOrInactiveUser_isRejected(int hedefId, string mesajParcasi)
    {
        var o = new Ortam();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.TeknisyenAtaAsync(100, hedefId, Resepsiyon));

        Assert.Contains(mesajParcasi, hata.Message);
        Assert.Equal(7, o.IsEmri.TeknisyenId);
    }

    [Fact]
    public async Task TeknisyenAta_deliveredOrder_isRejectedByDomain()
    {
        var o = new Ortam(parcaTutari: 0m);
        o.HazirYap();
        o.IsEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Resepsiyon, 5, Simdi, bakiye: 0m);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.TeknisyenAtaAsync(100, 8, Resepsiyon));
    }

    [Fact]
    public async Task DurumDegistir_technicianOnOwnOrder_moves()
    {
        var o = new Ortam();

        var sonuc = await o.Servis.DurumDegistirAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.Incelemede), Teknisyen7);

        Assert.Equal(IsEmriDurumu.Incelemede, sonuc.Durum);
        Assert.Equal(7, sonuc.DurumGecmisi.Last().KullaniciId);
        Assert.Equal(Simdi, sonuc.DurumGecmisi.Last().Tarih);
    }

    [Fact]
    public async Task DurumDegistir_technicianOnSomeoneElsesOrder_isRejected()
    {
        var o = new Ortam();
        var baskasi = new Oturum(8, "tek8", "T8", Rol.Teknisyen);

        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.DurumDegistirAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.Incelemede), baskasi));

        Assert.Equal(IsEmriDurumu.Beklemede, o.IsEmri.Durum);
    }

    [Fact]
    public async Task DurumDegistir_toDeliveredWithUnpaidBalance_receptionIsBlocked()
    {
        var o = new Ortam(parcaTutari: 1000m, odenen: 400m);
        o.HazirYap();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.DurumDegistirAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.TeslimEdildi), Resepsiyon));

        Assert.Contains("Kalan bakiye ödenmeden", hata.Message);
        Assert.Equal(IsEmriDurumu.Hazir, o.IsEmri.Durum);
    }

    [Fact]
    public async Task DurumDegistir_toDeliveredFullyPaid_succeedsWithOutcomeAndDate()
    {
        var o = new Ortam(parcaTutari: 1000m, odenen: 1000m);
        o.HazirYap();

        var sonuc = await o.Servis.DurumDegistirAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.TeslimEdildi), Resepsiyon);

        Assert.Equal(IsEmriDurumu.TeslimEdildi, sonuc.Durum);
        Assert.Equal(IsEmriSonucu.Onarildi, sonuc.Sonuc);
        Assert.Equal(Simdi, sonuc.TeslimTarihi);
    }

    [Fact]
    public async Task DurumDegistir_toDeliveredOverpaid_alsoNeedsManager()
    {
        var o = new Ortam(parcaTutari: 500m, odenen: 700m);
        o.HazirYap();

        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.DurumDegistirAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.TeslimEdildi), Resepsiyon));
    }

    [Fact]
    public async Task DurumDegistir_managerDeliversWithBalanceAndReason_marksIntervention()
    {
        var o = new Ortam(parcaTutari: 1000m, odenen: 400m);
        o.HazirYap();

        var sonuc = await o.Servis.DurumDegistirAsync(
            new DurumDegistirmeIstegi(100, IsEmriDurumu.TeslimEdildi, YoneticiNedeni: "Müşteri yarın ödeyecek"), Yonetici);

        var gecmis = sonuc.DurumGecmisi.Last();
        Assert.True(gecmis.YoneticiMudahalesi);
        Assert.Equal("Müşteri yarın ödeyecek", gecmis.Neden);
    }

    [Fact]
    public async Task DurumDegistir_managerDeliversWithBalanceButNoReason_isRejected()
    {
        var o = new Ortam(parcaTutari: 1000m, odenen: 400m);
        o.HazirYap();

        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.DurumDegistirAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.TeslimEdildi), Yonetici));
    }

    [Fact]
    public async Task DurumDegistir_cancelWithInspectionFeeChange_balanceUsesNewFeeAtDelivery()
    {
        var o = new Ortam(parcaTutari: 0m);
        await o.Servis.DurumDegistirAsync(
            new DurumDegistirmeIstegi(100, IsEmriDurumu.Iptal, Muayene: new MuayeneDegisikligi(150m, true)), Resepsiyon);

        // Toplam = muayene ucreti 150, odeme yok: bakiye 150, resepsiyon teslim edemez.
        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.DurumDegistirAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.TeslimEdildi), Resepsiyon));
    }

    [Fact]
    public async Task DurumDegistir_unknownOrder_throws()
    {
        var o = new Ortam();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.DurumDegistirAsync(new DurumDegistirmeIstegi(404, IsEmriDurumu.Incelemede), Resepsiyon));

        Assert.Contains("bulunamadı", hata.Message);
    }

    // --- D5: İptal / Onarılamadı'da stoktan düşülmüş parça uyarısı ---

    [Fact]
    public async Task DurumDegistirUyarilarla_cancelWithPartLines_warnsThatStockStaysDeducted()
    {
        var o = new Ortam();

        var sonuc = await o.Servis.DurumDegistirUyarilarlaAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.Iptal), Resepsiyon);

        Assert.Equal(IsEmriDurumu.Iptal, sonuc.IsEmri.Durum);
        var uyari = Assert.Single(sonuc.Uyarilar);
        Assert.Contains("1 parça kalemi", uyari);
        Assert.Contains("stok", uyari);
    }

    [Fact]
    public async Task DurumDegistirUyarilarla_unrepairableWithPartLines_warns()
    {
        var o = new Ortam();
        o.IsEmri.DurumDegistir(IsEmriDurumu.Incelemede, Rol.Teknisyen, 7, Simdi.AddDays(-1));

        var sonuc = await o.Servis.DurumDegistirUyarilarlaAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.Onarilamadi), Teknisyen7);

        Assert.Equal(IsEmriDurumu.Onarilamadi, sonuc.IsEmri.Durum);
        Assert.Single(sonuc.Uyarilar);
    }

    [Fact]
    public async Task DurumDegistirUyarilarla_cancelWithoutPartLines_hasNoWarning()
    {
        var o = new Ortam(parcaTutari: 0m);

        var sonuc = await o.Servis.DurumDegistirUyarilarlaAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.Iptal), Resepsiyon);

        Assert.Empty(sonuc.Uyarilar);
    }

    [Fact]
    public async Task DurumDegistirUyarilarla_nonClosingTransitionWithPartLines_hasNoWarning()
    {
        var o = new Ortam();

        var sonuc = await o.Servis.DurumDegistirUyarilarlaAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.Incelemede), Teknisyen7);

        Assert.Empty(sonuc.Uyarilar);
    }

    [Fact]
    public async Task DurumDegistirUyarilarla_closedToClosed_doesNotRepeatTheWarning()
    {
        var o = new Ortam();
        await o.Servis.DurumDegistirUyarilarlaAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.Iptal), Resepsiyon);

        var sonuc = await o.Servis.DurumDegistirUyarilarlaAsync(
            new DurumDegistirmeIstegi(100, IsEmriDurumu.Onarilamadi, "Yanlış kapanış"), Yonetici);

        Assert.Equal(IsEmriDurumu.Onarilamadi, sonuc.IsEmri.Durum);
        Assert.Empty(sonuc.Uyarilar);
    }

    [Fact]
    public async Task DurumDegistirUyarilarla_rejectedTransition_throwsInsteadOfReturningWarnings()
    {
        var o = new Ortam();

        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.DurumDegistirUyarilarlaAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.Iptal), Teknisyen7));

        Assert.Equal(IsEmriDurumu.Beklemede, o.IsEmri.Durum);
    }

    [Fact]
    public async Task DurumDegistir_plainOverload_stillReturnsTheOrder()
    {
        var o = new Ortam();

        var sonuc = await o.Servis.DurumDegistirAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.Iptal), Resepsiyon);

        Assert.Equal(IsEmriDurumu.Iptal, sonuc.Durum);
    }

    // --- Arıza tespiti girişi (I3, D14) ---

    private static async Task<Ortam> IncelemedeOrtamAsync()
    {
        var o = new Ortam();
        await o.Servis.DurumDegistirAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.Incelemede), Teknisyen7);
        return o;
    }

    [Fact]
    public async Task ArizaTespitiGir_assignedTechnician_savesFindingAndEstimate()
    {
        var o = await IncelemedeOrtamAsync();

        var sonuc = await o.Servis.ArizaTespitiGirAsync(100, "Batarya şişmiş", 850m, Teknisyen7);

        Assert.Equal(("Batarya şişmiş", 850m), (sonuc.ArizaTespiti, sonuc.TahminiUcret));
    }

    [Fact]
    public async Task ArizaTespitiGir_thenOnayBekliyor_isNowAllowed()
    {
        var o = await IncelemedeOrtamAsync();
        await o.Servis.ArizaTespitiGirAsync(100, "Batarya şişmiş", 850m, Teknisyen7);

        var sonuc = await o.Servis.DurumDegistirAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.OnayBekliyor), Teknisyen7);

        Assert.Equal(IsEmriDurumu.OnayBekliyor, sonuc.Durum);
    }

    [Fact]
    public async Task ArizaTespitiGir_managerOnAnyOpenOrder_isAllowed()
    {
        var o = await IncelemedeOrtamAsync();

        var sonuc = await o.Servis.ArizaTespitiGirAsync(100, "Anakart", 2000m, Yonetici);

        Assert.Equal("Anakart", sonuc.ArizaTespiti);
    }

    [Fact]
    public async Task ArizaTespitiGir_technicianOfAnotherOrder_isRefusedAndNothingChanges()
    {
        var o = await IncelemedeOrtamAsync();
        var baskasi = new Oturum(8, "tek8", "T8", Rol.Teknisyen);

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ArizaTespitiGirAsync(100, "Batarya", 100m, baskasi));

        Assert.Contains("kendisine atanan", hata.Message);
        Assert.Null(o.IsEmri.ArizaTespiti);
    }

    [Fact]
    public async Task ArizaTespitiGir_reception_isRefusedBeforeTouchingTheOrder()
    {
        var o = await IncelemedeOrtamAsync();
        var oncekiCagri = o.Calistirici.CagriSayisi;

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ArizaTespitiGirAsync(100, "Batarya", 100m, Resepsiyon));

        Assert.Contains("Teknisyen veya Yönetici", hata.Message);
        Assert.Equal(oncekiCagri, o.Calistirici.CagriSayisi);
    }

    [Fact]
    public async Task ArizaTespitiGir_whilePending_isRefused()
    {
        var o = new Ortam();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ArizaTespitiGirAsync(100, "Batarya", 100m, Teknisyen7));

        Assert.Contains("incelemeye alındıktan sonra", hata.Message);
    }

    [Fact]
    public async Task ArizaTespitiGir_blankFinding_isRefusedAndKeepsPreviousFinding()
    {
        var o = await IncelemedeOrtamAsync();
        await o.Servis.ArizaTespitiGirAsync(100, "İlk tespit", 100m, Teknisyen7);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ArizaTespitiGirAsync(100, "  ", 200m, Teknisyen7));

        Assert.Equal(("İlk tespit", 100m), (o.IsEmri.ArizaTespiti, o.IsEmri.TahminiUcret));
    }

    [Fact]
    public async Task ArizaTespitiGir_closedOrder_technicianRefused_managerNeedsReasonAndLeavesAuditRecord()
    {
        var o = await IncelemedeOrtamAsync();
        await o.Servis.ArizaTespitiGirAsync(100, "İlk tespit", 100m, Teknisyen7);
        await o.Servis.DurumDegistirAsync(new DurumDegistirmeIstegi(100, IsEmriDurumu.Onarilamadi), Teknisyen7);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ArizaTespitiGirAsync(100, "Düzeltme", 300m, Teknisyen7));
        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ArizaTespitiGirAsync(100, "Düzeltme", 300m, Yonetici));
        Assert.Equal("İlk tespit", o.IsEmri.ArizaTespiti);

        await o.Servis.ArizaTespitiGirAsync(100, "Düzeltme", 300m, Yonetici, kilitNedeni: "Yanlış girilmişti");

        Assert.Equal(("Düzeltme", 300m), (o.IsEmri.ArizaTespiti, o.IsEmri.TahminiUcret));
        Assert.Single(o.IsEmri.KilitMudahaleleri);
    }
}
