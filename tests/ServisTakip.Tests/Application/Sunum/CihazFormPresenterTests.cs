using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.Hatalar;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Application.Sunum;

public class CihazFormPresenterTests
{
    private const string Imei = "356938035643809";
    private const string BaskaImei = "490154203237518";

    private sealed class SahteGorunum : ICihazFormGorunumu
    {
        public CihazTuru Tur { get; set; } = CihazTuru.Telefon;
        public string Marka { get; set; } = "";
        public string Model { get; set; } = "";
        public string? Imei1 { get; set; }
        public string? Imei2 { get; set; }
        public string? SeriNo { get; set; }
        public string? DonanimNotu { get; set; }
        public bool TekrarCevabi { get; set; }
        public List<bool> MesgulDegerleri { get; } = [];
        public List<string> Hatalar { get; } = [];
        public List<IReadOnlyList<string>> OnayIstekleri { get; } = [];
        public List<int> Tamamlananlar { get; } = [];
        public Cihaz? Doldurulan { get; private set; }

        public bool Mesgul { set => MesgulDegerleri.Add(value); }

        public void Doldur(Cihaz cihaz) => Doldurulan = cihaz;

        public void HataGoster(string mesaj) => Hatalar.Add(mesaj);

        public bool TekrarOnayiIste(IReadOnlyList<string> mevcutKayitlar)
        {
            OnayIstekleri.Add(mevcutKayitlar);
            return TekrarCevabi;
        }

        public void KayitTamamlandi(int cihazId) => Tamamlananlar.Add(cihazId);
    }

    private sealed class Ortam
    {
        public BellekMusteriDeposu Musteriler { get; } = new();
        public BellekCihazDeposu Cihazlar { get; } = new();
        public SahteGorunum Gorunum { get; } = new();
        public List<Exception> Gunluk { get; } = [];
        public Musteri Musteri { get; }

        public Ortam(bool musteriAktif = true) => Musteri = Musteriler.Tohumla("Ali Veli", "5321112233", musteriAktif);

        public CihazFormPresenter Presenter(int? cihazId = null) =>
            new(Gorunum, new CihazServisi(Cihazlar, Musteriler), Musteri.Id, cihazId, Gunluk.Add);
    }

    [Fact]
    public async Task Kaydet_newPhone_savesPhoneWithNormalizedImei()
    {
        var o = new Ortam();
        o.Gorunum.Tur = CihazTuru.Telefon;
        o.Gorunum.Marka = "Apple";
        o.Gorunum.Model = "iPhone 13";
        o.Gorunum.Imei1 = "35 693803 564380 9";

        await o.Presenter().KaydetAsync();

        var telefon = Assert.IsType<Telefon>(Assert.Single(o.Cihazlar.Liste));
        Assert.Equal(Imei, telefon.Imei1);
        Assert.Equal(o.Musteri.Id, telefon.MusteriId);
        Assert.Equal([telefon.Id], o.Gorunum.Tamamlananlar);
    }

    [Fact]
    public async Task Kaydet_newComputer_savesHardwareNoteAndIgnoresImeiFields()
    {
        var o = new Ortam();
        o.Gorunum.Tur = CihazTuru.Bilgisayar;
        o.Gorunum.Marka = "Lenovo";
        o.Gorunum.Model = "T14";
        o.Gorunum.SeriNo = " pf123 ";
        o.Gorunum.DonanimNotu = "16 GB RAM";
        o.Gorunum.Imei1 = Imei; // bilgisayar için anlamsız; yok sayılmalı

        await o.Presenter().KaydetAsync();

        var bilgisayar = Assert.IsType<Bilgisayar>(Assert.Single(o.Cihazlar.Liste));
        Assert.Equal("PF123", bilgisayar.SeriNo);
        Assert.Equal("16 GB RAM", bilgisayar.DonanimNotu);
    }

    [Fact]
    public async Task Kaydet_duplicateImei_asksAndDoesNotSaveWhenDeclined()
    {
        var o = new Ortam();
        o.Cihazlar.Tohumla(new Telefon(o.Musteri.Id, "Apple", "Eski", Imei));
        o.Gorunum.Marka = "Apple";
        o.Gorunum.Model = "Yeni";
        o.Gorunum.Imei1 = Imei;
        o.Gorunum.TekrarCevabi = false;

        await o.Presenter().KaydetAsync();

        Assert.Single(o.Cihazlar.Liste);
        Assert.Empty(o.Gorunum.Tamamlananlar);
        var satirlar = Assert.Single(o.Gorunum.OnayIstekleri);
        Assert.Contains(satirlar, s => s.Contains("Eski"));
    }

    [Fact]
    public async Task Kaydet_duplicateImeiConfirmed_savesSecondDevice()
    {
        var o = new Ortam();
        o.Cihazlar.Tohumla(new Telefon(o.Musteri.Id, "Apple", "Eski", Imei));
        o.Gorunum.Marka = "Apple";
        o.Gorunum.Model = "Yeni";
        o.Gorunum.Imei1 = Imei;
        o.Gorunum.TekrarCevabi = true;

        await o.Presenter().KaydetAsync();

        Assert.Equal(2, o.Cihazlar.Liste.Count);
        Assert.Single(o.Gorunum.Tamamlananlar);
    }

    [Fact]
    public async Task Kaydet_invalidInput_showsRuleMessage()
    {
        var o = new Ortam();
        o.Gorunum.Marka = "  ";
        o.Gorunum.Model = "X";

        await o.Presenter().KaydetAsync();

        Assert.Empty(o.Cihazlar.Liste);
        Assert.Single(o.Gorunum.Hatalar);
        Assert.Empty(o.Gunluk);
        Assert.Equal([true, false], o.Gorunum.MesgulDegerleri);
    }

    [Fact]
    public async Task Kaydet_inactiveCustomer_showsServiceMessage()
    {
        var o = new Ortam(musteriAktif: false);
        o.Gorunum.Marka = "Apple";
        o.Gorunum.Model = "iPhone";

        await o.Presenter().KaydetAsync();

        Assert.Empty(o.Cihazlar.Liste);
        Assert.Contains("Pasif müşteriye", Assert.Single(o.Gorunum.Hatalar));
    }

    [Fact]
    public async Task Kaydet_unexpectedError_showsGenericMessageAndLogs()
    {
        var o = new Ortam();
        o.Cihazlar.TekrarBulOncesi = () => throw new InvalidOperationException("baglanti dizesi: Password=x");
        o.Gorunum.Marka = "Apple";
        o.Gorunum.Model = "iPhone";

        await o.Presenter().KaydetAsync();

        Assert.Equal([HataCevirici.BeklenmeyenHataMesaji], o.Gorunum.Hatalar);
        Assert.Single(o.Gunluk);
    }

    [Fact]
    public async Task Kaydet_secondCallWhileBusy_isIgnored()
    {
        var o = new Ortam();
        var engel = new TaskCompletionSource();
        o.Cihazlar.TekrarBulOncesi = () => engel.Task;
        o.Gorunum.Marka = "Apple";
        o.Gorunum.Model = "iPhone";
        var presenter = o.Presenter();

        var birinci = presenter.KaydetAsync();
        var ikinci = presenter.KaydetAsync();

        var biten = await Task.WhenAny(ikinci, Task.Delay(2000));
        Assert.Same(ikinci, biten);
        engel.SetResult();
        await birinci;

        Assert.Single(o.Cihazlar.Liste);
    }

    [Fact]
    public async Task Yukle_editMode_fillsViewWithStoredDevice()
    {
        var o = new Ortam();
        var telefon = o.Cihazlar.Tohumla(new Telefon(o.Musteri.Id, "Apple", "iPhone", Imei));

        await o.Presenter(telefon.Id).YukleAsync();

        Assert.Same(telefon, o.Gorunum.Doldurulan);
    }

    [Fact]
    public async Task Yukle_unknownDevice_showsNotFound()
    {
        var o = new Ortam();

        await o.Presenter(cihazId: 42).YukleAsync();

        Assert.Null(o.Gorunum.Doldurulan);
        Assert.Contains("bulunamadı", Assert.Single(o.Gorunum.Hatalar));
    }

    [Fact]
    public async Task Kaydet_editPhone_updatesInPlaceAndIgnoresTamperedType()
    {
        var o = new Ortam();
        var telefon = o.Cihazlar.Tohumla(new Telefon(o.Musteri.Id, "Apple", "iPhone", Imei));
        var presenter = o.Presenter(telefon.Id);
        await presenter.YukleAsync();
        o.Gorunum.Tur = CihazTuru.Bilgisayar; // tür sonradan değiştirilemez; görünüm ne derse desin
        o.Gorunum.Marka = "Apple";
        o.Gorunum.Model = "iPhone 14";
        o.Gorunum.Imei1 = Imei;
        o.Gorunum.Imei2 = BaskaImei;

        await presenter.KaydetAsync();

        Assert.Single(o.Cihazlar.Liste);
        Assert.Equal("iPhone 14", telefon.Model);
        Assert.Equal(BaskaImei, telefon.Imei2);
        Assert.Equal([telefon.Id], o.Gorunum.Tamamlananlar);
        Assert.Empty(o.Gorunum.OnayIstekleri); // kendi IMEI'si yüzünden uyarmamalı
    }

    [Fact]
    public async Task Kaydet_editComputer_updatesHardwareNote()
    {
        var o = new Ortam();
        var pc = o.Cihazlar.Tohumla(new Bilgisayar(o.Musteri.Id, "Lenovo", "T14", "PF1"));
        var presenter = o.Presenter(pc.Id);
        o.Gorunum.Marka = "Lenovo";
        o.Gorunum.Model = "T14";
        o.Gorunum.SeriNo = "PF1";
        o.Gorunum.DonanimNotu = "SSD değişti";

        await presenter.KaydetAsync();

        Assert.Equal("SSD değişti", pc.DonanimNotu);
    }
}
