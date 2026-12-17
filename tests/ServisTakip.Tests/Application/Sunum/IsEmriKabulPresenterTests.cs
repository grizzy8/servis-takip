using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application.Sunum;

public class IsEmriKabulPresenterTests
{
    private static readonly DateTime Simdi = new(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Oturum Resepsiyon = new(5, "resp", "Recep Siyon", Rol.Resepsiyon);
    private static readonly Oturum Teknisyen = new(7, "tek", "Tek Nisyen", Rol.Teknisyen);

    private sealed class SahteGorunum : IIsEmriKabulGorunumu
    {
        public string MusteriAramaMetni { get; set; } = "";
        public string ArizaSikayeti { get; set; } = "Ekran kırık";
        public string? Aksesuarlar { get; set; } = "Kılıf";
        public string? OnDurum { get; set; } = "Çizik var";
        public bool KilitHesapOnayi { get; set; } = true;
        public bool VeriKaybiOnayi { get; set; } = true;
        public decimal MuayeneUcreti { get; set; } = 150m;
        public bool MuayeneUcretiAlinir { get; set; } = true;
        public Func<int?> MusteriFormuIslemi { get; set; } = () => null;
        public Func<int, int?> CihazFormuIslemi { get; set; } = _ => null;

        public List<bool> MesgulDegerleri { get; } = [];
        public List<(IReadOnlyList<MusteriSatiri> Liste, int? SeciliId)> Musteriler { get; } = [];
        public List<(IReadOnlyList<CihazSatiri> Liste, int? SeciliId)> Cihazlar { get; } = [];
        public List<IReadOnlyList<IsEmriListeSatiri>> Oncekiler { get; } = [];
        public List<string?> Garantiler { get; } = [];
        public List<string> Hatalar { get; } = [];
        public List<(int Id, string No)> Kayitlar { get; } = [];
        public int AramaTemizlendi { get; private set; }
        public List<int> AcilanCihazFormlari { get; } = [];

        public bool Mesgul { set => MesgulDegerleri.Add(value); }

        public void MusterileriGoster(IReadOnlyList<MusteriSatiri> musteriler, int? seciliId) => Musteriler.Add((musteriler, seciliId));
        public void CihazlariGoster(IReadOnlyList<CihazSatiri> cihazlar, int? seciliId) => Cihazlar.Add((cihazlar, seciliId));
        public void OncekiIsEmirleriniGoster(IReadOnlyList<IsEmriListeSatiri> isEmirleri) => Oncekiler.Add(isEmirleri);
        public void GarantiGoster(string? metin) => Garantiler.Add(metin);
        public void AramayiTemizle() { AramaTemizlendi++; MusteriAramaMetni = ""; }
        public void HataGoster(string mesaj) => Hatalar.Add(mesaj);
        public int? MusteriFormunuAc() => MusteriFormuIslemi();
        public int? CihazFormunuAc(int musteriId) { AcilanCihazFormlari.Add(musteriId); return CihazFormuIslemi(musteriId); }
        public void KayitTamamlandi(int isEmriId, string isEmriNo) => Kayitlar.Add((isEmriId, isEmriNo));
    }

    private sealed class Ortam
    {
        public SahteGorunum Gorunum { get; } = new();
        public BellekMusteriDeposu Musteriler { get; } = new();
        public BellekCihazDeposu Cihazlar { get; } = new();
        public BellekIsEmriDeposu IsEmirleri { get; } = new();
        public SahteIsEmriSorguDeposu Sorgu { get; } = new();
        public List<Exception> Gunluk { get; } = [];
        public Musteri Ali { get; }
        public Telefon Iphone { get; }
        public Telefon Samsung { get; }

        public Ortam()
        {
            Ali = Musteriler.Tohumla("Ali Veli", "5321112233");
            Iphone = Cihazlar.Tohumla(new Telefon(Ali.Id, "Apple", "iPhone 13"));
            Samsung = Cihazlar.Tohumla(new Telefon(Ali.Id, "Samsung", "S21"));
        }

        public IsEmriKabulPresenter Presenter(Oturum? oturum = null) => new(
            Gorunum,
            new IsEmriAcmaServisi(IsEmirleri, Cihazlar, Musteriler, new SabitZaman(Simdi)),
            new MusteriServisi(Musteriler),
            new CihazServisi(Cihazlar, Musteriler),
            new IsEmriSorguServisi(Sorgu),
            oturum ?? Resepsiyon,
            Gunluk.Add);

        /// <summary>Teslim edilmiş eski iş emri: hem iş emri deposuna hem liste sorgusuna (aynı kimlikle) girer.</summary>
        public IsEmri TeslimEdilmisEkle(Cihaz cihaz, DateTime teslim, IsEmriSonucu sonuc = IsEmriSonucu.Onarildi, int garantiGun = 30)
        {
            var ie = IsEmri.Ac("2026-000900", cihaz.Id, 1, "Eski arıza", true, true, 0m, false, teslim.AddDays(-3));
            ie.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, 1, teslim, "test", sonuc, 0m);
            IsEmirleri.Tohumla(ie);
            IsEmirleri.Kalemler[ie.Id] = [new GarantiKalemi("Ekran", garantiGun)];
            Sorgu.SatirEkle(cihaz.MusteriId, ie.IsEmriNo, IsEmriDurumu.TeslimEdildi, cihazId: cihaz.Id);
            return ie;
        }
    }

    [Fact]
    public async Task Yukle_listsActiveCustomersOnly()
    {
        var o = new Ortam();
        o.Musteriler.Tohumla("Pasif Kişi", "5329998877", aktif: false);

        await o.Presenter().YukleAsync();

        Assert.Equal(["Ali Veli"], o.Gorunum.Musteriler[^1].Liste.Select(m => m.AdSoyad));
    }

    [Fact]
    public async Task MusteriAra_usesSearchTextAndKeepsSelectionOnlyIfStillListed()
    {
        var o = new Ortam();
        o.Musteriler.Tohumla("Zeynep Kaya", "5325556677");
        var p = o.Presenter();
        await p.YukleAsync();
        await p.MusteriSecildiAsync(o.Ali.Id);

        o.Gorunum.MusteriAramaMetni = "Zeynep";
        await p.MusteriAraAsync();

        Assert.Equal(["Zeynep Kaya"], o.Gorunum.Musteriler[^1].Liste.Select(m => m.AdSoyad));
        Assert.Null(o.Gorunum.Musteriler[^1].SeciliId);
        Assert.Empty(o.Gorunum.Cihazlar[^1].Liste); // seçim düştü: cihaz listesi boşaldı
    }

    [Fact]
    public async Task MusteriSecildi_showsOnlyActiveDevicesAndClearsPreviousSelections()
    {
        var o = new Ortam();
        o.Cihazlar.Tohumla(new Telefon(o.Ali.Id, "Nokia", "3310"), aktif: false);
        var p = o.Presenter();

        await p.MusteriSecildiAsync(o.Ali.Id);

        var (liste, secili) = o.Gorunum.Cihazlar[^1];
        Assert.Equal(["iPhone 13", "S21"], liste.Select(c => c.Model));
        Assert.Null(secili); // birden fazla cihaz: kullanıcı seçer
        Assert.Empty(o.Gorunum.Oncekiler[^1]);
        Assert.Null(o.Gorunum.Garantiler[^1]);
    }

    [Fact]
    public async Task MusteriSecildi_singleDevice_isPreselectedAndLoadsPreviousOrders()
    {
        var o = new Ortam();
        var tek = o.Musteriler.Tohumla("Tek Cihazlı", "5324443322");
        var cihaz = o.Cihazlar.Tohumla(new Telefon(tek.Id, "Xiaomi", "Note 11"));
        o.TeslimEdilmisEkle(cihaz, Simdi.AddDays(-5));

        await o.Presenter().MusteriSecildiAsync(tek.Id);

        Assert.Equal(cihaz.Id, o.Gorunum.Cihazlar[^1].SeciliId);
        Assert.Single(o.Gorunum.Oncekiler[^1]);
    }

    [Fact]
    public async Task CihazSecildi_listsOnlyDeliveredOrdersOfThatDevice()
    {
        var o = new Ortam();
        o.TeslimEdilmisEkle(o.Iphone, Simdi.AddDays(-5));
        o.Sorgu.SatirEkle(o.Ali.Id, "2026-000800", IsEmriDurumu.Onarimda, cihazId: o.Iphone.Id); // teslim edilmemiş
        o.Sorgu.SatirEkle(o.Ali.Id, "2026-000801", IsEmriDurumu.TeslimEdildi, cihazId: o.Samsung.Id); // başka cihaz
        var p = o.Presenter();
        await p.MusteriSecildiAsync(o.Ali.Id);

        await p.CihazSecildiAsync(o.Iphone.Id);

        Assert.Equal(["2026-000900"], o.Gorunum.Oncekiler[^1].Select(s => s.IsEmriNo));
        Assert.Equal([IsEmriDurumu.TeslimEdildi], o.Sorgu.SonSorgu!.Durumlar);
    }

    [Fact]
    public async Task OncekiSecildi_withinWarranty_showsWarrantySummary()
    {
        var o = new Ortam();
        var eski = o.TeslimEdilmisEkle(o.Iphone, Simdi.AddDays(-5), garantiGun: 30);
        var p = o.Presenter();
        await p.MusteriSecildiAsync(o.Ali.Id);
        await p.CihazSecildiAsync(o.Iphone.Id);

        await p.OncekiSecildiAsync(eski.Id);

        var metin = o.Gorunum.Garantiler[^1]!;
        Assert.StartsWith("Garanti kapsamında", metin);
        Assert.Contains("Ekran", metin);
    }

    [Fact]
    public async Task OncekiSecildi_ruleViolation_showsMessageAndClearsWarranty()
    {
        var o = new Ortam();
        var baskaCihazEmri = o.TeslimEdilmisEkle(o.Samsung, Simdi.AddDays(-5));
        var p = o.Presenter();
        await p.MusteriSecildiAsync(o.Ali.Id);
        await p.CihazSecildiAsync(o.Iphone.Id);

        await p.OncekiSecildiAsync(baskaCihazEmri.Id); // aynı cihaza ait değil

        Assert.Equal(["Önceki iş emri aynı cihaza ait olmalıdır."], o.Gorunum.Hatalar);
        Assert.Null(o.Gorunum.Garantiler[^1]);
        Assert.Empty(o.Gunluk);
    }

    [Fact]
    public async Task Kaydet_opensOrderWithFormValuesAndReportsNumber()
    {
        var o = new Ortam();
        var p = o.Presenter();
        await p.MusteriSecildiAsync(o.Ali.Id);
        await p.CihazSecildiAsync(o.Iphone.Id);

        await p.KaydetAsync();

        var ie = Assert.Single(o.IsEmirleri.Liste);
        Assert.Equal(o.Iphone.Id, ie.CihazId);
        Assert.Equal("Ekran kırık", ie.ArizaSikayeti);
        Assert.Equal("Kılıf", ie.Aksesuarlar);
        Assert.Equal("Çizik var", ie.OnDurum);
        Assert.True(ie.KilitHesapOnayi);
        Assert.True(ie.VeriKaybiOnayi);
        Assert.Equal(150m, ie.MuayeneUcreti);
        Assert.True(ie.MuayeneUcretiAlinir);
        Assert.Equal(Resepsiyon.KullaniciId, ie.OlusturanId);
        Assert.Equal([(ie.Id, ie.IsEmriNo)], o.Gorunum.Kayitlar);
        Assert.Equal([true, false], o.Gorunum.MesgulDegerleri);
    }

    [Fact]
    public async Task Kaydet_withPreviousOrder_linksIt()
    {
        var o = new Ortam();
        var eski = o.TeslimEdilmisEkle(o.Iphone, Simdi.AddDays(-5));
        var p = o.Presenter();
        await p.MusteriSecildiAsync(o.Ali.Id);
        await p.CihazSecildiAsync(o.Iphone.Id);
        await p.OncekiSecildiAsync(eski.Id);

        await p.KaydetAsync();

        Assert.Equal(eski.Id, o.IsEmirleri.Liste.Last().OncekiIsEmriId);
    }

    [Fact]
    public async Task Kaydet_previousSelectionCleared_doesNotLinkPrevious()
    {
        var o = new Ortam();
        var eski = o.TeslimEdilmisEkle(o.Iphone, Simdi.AddDays(-5));
        var p = o.Presenter();
        await p.MusteriSecildiAsync(o.Ali.Id);
        await p.CihazSecildiAsync(o.Iphone.Id);
        await p.OncekiSecildiAsync(eski.Id);
        await p.OncekiSecildiAsync(null);

        await p.KaydetAsync();

        Assert.Null(o.IsEmirleri.Liste.Last().OncekiIsEmriId);
        Assert.Null(o.Gorunum.Garantiler[^1]);
    }

    [Fact]
    public async Task Kaydet_noCustomerOrDevice_asksForThemWithoutSaving()
    {
        var o = new Ortam();
        var p = o.Presenter();

        await p.KaydetAsync();
        await p.MusteriSecildiAsync(o.Ali.Id);
        await p.KaydetAsync();

        Assert.Equal(["Önce müşteriyi seçin.", "Cihaz seçin."], o.Gorunum.Hatalar);
        Assert.Empty(o.IsEmirleri.Liste);
        Assert.Empty(o.Gorunum.Kayitlar);
    }

    [Fact]
    public async Task Kaydet_emptyComplaint_showsRuleMessageAndKeepsFormOpen()
    {
        var o = new Ortam();
        var p = o.Presenter();
        await p.MusteriSecildiAsync(o.Ali.Id);
        await p.CihazSecildiAsync(o.Iphone.Id);
        o.Gorunum.ArizaSikayeti = "  ";

        await p.KaydetAsync();

        Assert.Single(o.Gorunum.Hatalar);
        Assert.Empty(o.Gorunum.Kayitlar);
        Assert.Empty(o.IsEmirleri.Liste);
        Assert.Equal([true, false], o.Gorunum.MesgulDegerleri); // hata sonrası düğmeler açılır
    }

    [Fact]
    public async Task Kaydet_technician_isRefusedByRuleAndNothingSaved()
    {
        var o = new Ortam();
        var p = o.Presenter(Teknisyen);
        await p.MusteriSecildiAsync(o.Ali.Id);
        await p.CihazSecildiAsync(o.Iphone.Id);

        await p.KaydetAsync();

        Assert.Equal(["İş emrini yalnızca Resepsiyon veya Yönetici açabilir."], o.Gorunum.Hatalar);
        Assert.Empty(o.IsEmirleri.Liste);
    }

    [Fact]
    public async Task Kaydet_unexpectedFailure_showsGenericMessageAndLogs()
    {
        var o = new Ortam();
        o.IsEmirleri.EklemeHatasi = new InvalidOperationException("Host=gizli;Password=abc");
        var p = o.Presenter();
        await p.MusteriSecildiAsync(o.Ali.Id);
        await p.CihazSecildiAsync(o.Iphone.Id);

        await p.KaydetAsync();

        var mesaj = Assert.Single(o.Gorunum.Hatalar);
        Assert.DoesNotContain("Password", mesaj);
        Assert.Single(o.Gunluk);
        Assert.Empty(o.Gorunum.Kayitlar);
    }

    [Fact]
    public async Task Kaydet_doubleClick_secondCallIgnoredWhileSaving()
    {
        var o = new Ortam();
        var p = o.Presenter();
        await p.MusteriSecildiAsync(o.Ali.Id);
        await p.CihazSecildiAsync(o.Iphone.Id);
        var gecikme = new TaskCompletionSource();
        o.IsEmirleri.EklemeOncesi = () => gecikme.Task;

        var ilk = p.KaydetAsync();
        var ikinci = p.KaydetAsync(); // ilk kayıt sürerken ikinci tıklama
        gecikme.SetResult();
        await Task.WhenAll(ilk, ikinci);

        Assert.Single(o.IsEmirleri.Liste);
        Assert.Single(o.Gorunum.Kayitlar);
    }

    [Fact]
    public async Task YeniMusteri_created_clearsSearchSelectsCustomerAndLoadsDevices()
    {
        var o = new Ortam();
        var yeni = o.Musteriler.Tohumla("Yeni Gelen", "5320001122");
        var cihaz = o.Cihazlar.Tohumla(new Telefon(yeni.Id, "Oppo", "A74"));
        var p = o.Presenter();
        await p.YukleAsync();
        o.Gorunum.MusteriAramaMetni = "bulunmaz";
        o.Gorunum.MusteriFormuIslemi = () => yeni.Id;

        await p.YeniMusteriAsync();

        Assert.Equal(1, o.Gorunum.AramaTemizlendi);
        Assert.Equal(yeni.Id, o.Gorunum.Musteriler[^1].SeciliId);
        Assert.Equal(cihaz.Id, o.Gorunum.Cihazlar[^1].SeciliId);
    }

    [Fact]
    public async Task YeniMusteri_cancelled_changesNothing()
    {
        var o = new Ortam();
        var p = o.Presenter();
        await p.YukleAsync();
        var liste = o.Gorunum.Musteriler.Count;

        await p.YeniMusteriAsync();

        Assert.Equal(liste, o.Gorunum.Musteriler.Count);
        Assert.Equal(0, o.Gorunum.AramaTemizlendi);
    }

    [Fact]
    public async Task YeniCihaz_withoutCustomer_asksToSelectCustomerFirst()
    {
        var o = new Ortam();

        await o.Presenter().YeniCihazAsync();

        Assert.Equal(["Önce müşteriyi seçin."], o.Gorunum.Hatalar);
        Assert.Empty(o.Gorunum.AcilanCihazFormlari);
    }

    [Fact]
    public async Task YeniCihaz_created_reloadsDevicesAndSelectsNewOne()
    {
        var o = new Ortam();
        var p = o.Presenter();
        await p.MusteriSecildiAsync(o.Ali.Id);
        var yeni = o.Cihazlar.Tohumla(new Telefon(o.Ali.Id, "Huawei", "P30"));
        o.Gorunum.CihazFormuIslemi = _ => yeni.Id;

        await p.YeniCihazAsync();

        Assert.Equal([o.Ali.Id], o.Gorunum.AcilanCihazFormlari);
        Assert.Equal(yeni.Id, o.Gorunum.Cihazlar[^1].SeciliId);
        Assert.Contains(o.Gorunum.Cihazlar[^1].Liste, c => c.Id == yeni.Id);
    }

    [Fact]
    public async Task MusteriAra_lastRequestWins_slowOlderResultIsDiscarded()
    {
        var o = new Ortam();
        o.Musteriler.Tohumla("Zeynep Kaya", "5325556677");
        var p = o.Presenter();
        var yavas = new TaskCompletionSource();
        var cagri = 0;
        o.Musteriler.AramaOncesi = async () =>
        {
            if (Interlocked.Increment(ref cagri) == 1) { await yavas.Task; }
        };

        o.Gorunum.MusteriAramaMetni = "Ali";
        var eski = p.MusteriAraAsync();
        o.Gorunum.MusteriAramaMetni = "Zeynep";
        await p.MusteriAraAsync();
        yavas.SetResult();
        await eski;

        Assert.Single(o.Gorunum.Musteriler);
        Assert.Equal(["Zeynep Kaya"], o.Gorunum.Musteriler[^1].Liste.Select(m => m.AdSoyad));
    }

    [Fact]
    public async Task CihazDegisti_afterPreviousSelected_previousLinkIsDropped()
    {
        var o = new Ortam();
        var eski = o.TeslimEdilmisEkle(o.Iphone, Simdi.AddDays(-5));
        var p = o.Presenter();
        await p.MusteriSecildiAsync(o.Ali.Id);
        await p.CihazSecildiAsync(o.Iphone.Id);
        await p.OncekiSecildiAsync(eski.Id);

        await p.CihazSecildiAsync(o.Samsung.Id);
        await p.KaydetAsync();

        Assert.Equal(o.Samsung.Id, o.IsEmirleri.Liste.Last().CihazId);
        Assert.Null(o.IsEmirleri.Liste.Last().OncekiIsEmriId);
        Assert.Null(o.Gorunum.Garantiler[^1]);
    }
}
