using ServisTakip.Application.Hatalar;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Sunum;

namespace ServisTakip.Tests.Application.Sunum;

public class MusteriFormPresenterTests
{
    private sealed class SahteGorunum : IMusteriFormGorunumu
    {
        public string AdSoyad { get; set; } = "";
        public string Telefon { get; set; } = "";
        public string? Eposta { get; set; }
        public string? Not { get; set; }
        public bool TekrarCevabi { get; set; }
        public List<bool> MesgulDegerleri { get; } = [];
        public List<string> Hatalar { get; } = [];
        public List<IReadOnlyList<string>> OnayIstekleri { get; } = [];
        public List<int> Tamamlananlar { get; } = [];
        public (string Ad, string Telefon, string? Eposta, string? Not)? Doldurulan { get; private set; }

        public bool Mesgul { set => MesgulDegerleri.Add(value); }

        public void Doldur(string adSoyad, string telefon, string? eposta, string? not)
        {
            Doldurulan = (adSoyad, telefon, eposta, not);
        }

        public void HataGoster(string mesaj) => Hatalar.Add(mesaj);

        public bool TekrarOnayiIste(IReadOnlyList<string> mevcutKayitlar)
        {
            OnayIstekleri.Add(mevcutKayitlar);
            return TekrarCevabi;
        }

        public void KayitTamamlandi(int musteriId) => Tamamlananlar.Add(musteriId);
    }

    private static (MusteriFormPresenter Presenter, SahteGorunum Gorunum, BellekMusteriDeposu Depo, List<Exception> Gunluk) Kur(int? musteriId = null)
    {
        var depo = new BellekMusteriDeposu();
        var gorunum = new SahteGorunum();
        var gunluk = new List<Exception>();
        return (new MusteriFormPresenter(gorunum, new MusteriServisi(depo), musteriId, gunluk.Add), gorunum, depo, gunluk);
    }

    [Fact]
    public async Task Kaydet_newCustomer_savesAndReportsCompletion()
    {
        var (presenter, gorunum, depo, _) = Kur();
        gorunum.AdSoyad = "Ali Veli";
        gorunum.Telefon = "0532 111 22 33";
        gorunum.Eposta = "ali@ornek.com";

        await presenter.KaydetAsync();

        var kayit = Assert.Single(depo.Liste);
        Assert.Equal("5321112233", kayit.TelefonNorm);
        Assert.Equal([kayit.Id], gorunum.Tamamlananlar);
        Assert.Empty(gorunum.Hatalar);
        Assert.Empty(gorunum.OnayIstekleri);
    }

    [Fact]
    public async Task Kaydet_busyFlagIsSetDuringSaveAndAlwaysReleased()
    {
        var (presenter, gorunum, _, _) = Kur();
        gorunum.AdSoyad = "";
        gorunum.Telefon = "";

        await presenter.KaydetAsync();

        Assert.Equal([true, false], gorunum.MesgulDegerleri);
    }

    [Fact]
    public async Task Kaydet_invalidInput_showsRuleMessageAndDoesNotComplete()
    {
        var (presenter, gorunum, depo, gunluk) = Kur();
        gorunum.AdSoyad = "   ";
        gorunum.Telefon = "5321112233";

        await presenter.KaydetAsync();

        Assert.Empty(depo.Liste);
        Assert.Empty(gorunum.Tamamlananlar);
        var mesaj = Assert.Single(gorunum.Hatalar);
        Assert.False(string.IsNullOrWhiteSpace(mesaj));
        Assert.Empty(gunluk); // kural hatası beklenen durumdur, hata günlüğünü doldurmaz
    }

    [Fact]
    public async Task Kaydet_samePhone_asksConfirmationAndDoesNotSaveWhenDeclined()
    {
        var (presenter, gorunum, depo, _) = Kur();
        depo.Tohumla("Mevcut Kişi", "0532 111 22 33");
        gorunum.AdSoyad = "Yeni Kişi";
        gorunum.Telefon = "+90 532 111 22 33";
        gorunum.TekrarCevabi = false;

        await presenter.KaydetAsync();

        Assert.Single(depo.Liste);
        Assert.Empty(gorunum.Tamamlananlar);
        Assert.Empty(gorunum.Hatalar);
        var satirlar = Assert.Single(gorunum.OnayIstekleri);
        Assert.Contains(satirlar, s => s.Contains("Mevcut Kişi"));
    }

    [Fact]
    public async Task Kaydet_samePhoneConfirmed_savesSecondCustomer()
    {
        var (presenter, gorunum, depo, _) = Kur();
        depo.Tohumla("Mevcut Kişi", "5321112233");
        gorunum.AdSoyad = "Yeni Kişi";
        gorunum.Telefon = "5321112233";
        gorunum.TekrarCevabi = true;

        await presenter.KaydetAsync();

        Assert.Equal(2, depo.Liste.Count);
        Assert.Single(gorunum.Tamamlananlar);
        Assert.Single(gorunum.OnayIstekleri);
    }

    [Fact]
    public async Task Kaydet_unexpectedError_showsGenericMessageAndLogsDetail()
    {
        var (presenter, gorunum, depo, gunluk) = Kur();
        depo.TelefonlaBulOncesi = () => throw new InvalidOperationException("SELECT gizli_tablo FROM x");
        gorunum.AdSoyad = "Ali Veli";
        gorunum.Telefon = "5321112233";

        await presenter.KaydetAsync();

        Assert.Equal([HataCevirici.BeklenmeyenHataMesaji], gorunum.Hatalar);
        Assert.DoesNotContain("gizli_tablo", gorunum.Hatalar[0]);
        Assert.Single(gunluk);
        Assert.Equal([true, false], gorunum.MesgulDegerleri);
    }

    [Fact]
    public async Task Kaydet_secondCallWhileBusy_isIgnored()
    {
        var (presenter, gorunum, depo, _) = Kur();
        var engel = new TaskCompletionSource();
        depo.TelefonlaBulOncesi = () => engel.Task;
        gorunum.AdSoyad = "Ali Veli";
        gorunum.Telefon = "5321112233";

        var birinci = presenter.KaydetAsync();
        var ikinci = presenter.KaydetAsync();

        var biten = await Task.WhenAny(ikinci, Task.Delay(2000));
        Assert.Same(ikinci, biten); // koruma yoksa ikinci çağrı da engelde takılır
        engel.SetResult();
        await birinci;

        Assert.Single(depo.Liste);
        Assert.Single(gorunum.Tamamlananlar);
    }

    [Fact]
    public async Task Yukle_editMode_fillsViewFromStoredCustomer()
    {
        var (presenter, gorunum, depo, _) = Kur(musteriId: 1);
        var m = depo.Tohumla("Ali Veli", "0532 111 22 33");
        m.IletisimNotuGuncelle("ali@ornek.com", "Sabah arayın");

        await presenter.YukleAsync();

        Assert.NotNull(gorunum.Doldurulan);
        Assert.Equal("Ali Veli", gorunum.Doldurulan!.Value.Ad);
        Assert.Equal("ali@ornek.com", gorunum.Doldurulan.Value.Eposta);
        Assert.Equal("Sabah arayın", gorunum.Doldurulan.Value.Not);
    }

    [Fact]
    public async Task Kaydet_editModeRecordChangedSinceFormOpened_showsConflictMessageAndDoesNotSave()
    {
        var (presenter, gorunum, depo, _) = Kur(musteriId: 1);
        var m = depo.Tohumla("Ali Veli", "0532 111 22 33");
        await presenter.YukleAsync();
        // Form açıkken başka bir kullanıcı kaydı değiştirdi: sürüm (xmin) ilerler.
        typeof(ServisTakip.Domain.Varliklar.Musteri).GetProperty(nameof(m.Surum))!.SetValue(m, m.Surum + 1);
        gorunum.AdSoyad = "Ali Veli (eski görüntüden)";
        gorunum.Telefon = "0532 111 22 33";

        await presenter.KaydetAsync();

        Assert.Contains("başka bir kullanıcı", Assert.Single(gorunum.Hatalar));
        Assert.Equal("Ali Veli", m.AdSoyad);
        Assert.Empty(gorunum.Tamamlananlar);
    }

    [Fact]
    public async Task Yukle_newMode_doesNothing()
    {
        var (presenter, gorunum, _, _) = Kur();

        await presenter.YukleAsync();

        Assert.Null(gorunum.Doldurulan);
        Assert.Empty(gorunum.Hatalar);
    }

    [Fact]
    public async Task Yukle_unknownId_showsNotFoundMessage()
    {
        var (presenter, gorunum, _, _) = Kur(musteriId: 99);

        await presenter.YukleAsync();

        Assert.Null(gorunum.Doldurulan);
        Assert.Contains("bulunamadı", Assert.Single(gorunum.Hatalar));
    }

    [Fact]
    public async Task Kaydet_editMode_updatesSameCustomerWithoutWarningAboutItself()
    {
        var (presenter, gorunum, depo, _) = Kur(musteriId: 1);
        var m = depo.Tohumla("Ali Veli", "5321112233");
        gorunum.AdSoyad = "Ali Veli Yılmaz";
        gorunum.Telefon = "0532 111 22 33";

        await presenter.KaydetAsync();

        Assert.Single(depo.Liste);
        Assert.Equal("Ali Veli Yılmaz", m.AdSoyad);
        Assert.Equal([1], gorunum.Tamamlananlar);
        Assert.Empty(gorunum.OnayIstekleri);
    }
}
