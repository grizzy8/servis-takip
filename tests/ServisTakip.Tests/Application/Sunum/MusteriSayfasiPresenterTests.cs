using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.Hatalar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Sunum;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Application.Sunum;

public class MusteriSayfasiPresenterTests
{
    private static readonly Oturum Resepsiyon = new(5, "resp", "Recep Siyon", Rol.Resepsiyon);
    private static readonly Oturum Teknisyen = new(7, "tek", "Tek Nisyen", Rol.Teknisyen);

    private sealed class SahteGorunum : IMusteriSayfasiGorunumu
    {
        public string AramaMetni { get; set; } = "";
        public bool PasifleriGoster { get; set; }
        public bool OnayCevabi { get; set; } = true;
        public Func<int?, int?> MusteriFormuIslemi { get; set; } = _ => null;
        public Func<int, int?, int?> CihazFormuIslemi { get; set; } = (_, _) => null;

        public List<bool> MesgulDegerleri { get; } = [];
        public List<(IReadOnlyList<MusteriSatiri> Satirlar, int? SeciliId)> Listeler { get; } = [];
        public List<MusteriKarti?> Kartlar { get; } = [];
        public List<string> Hatalar { get; } = [];
        public List<string> Onaylar { get; } = [];
        public List<int?> AcilanMusteriFormlari { get; } = [];
        public List<(int MusteriId, int? CihazId)> AcilanCihazFormlari { get; } = [];
        public int AramaTemizlendi { get; private set; }

        public bool Mesgul { set => MesgulDegerleri.Add(value); }

        public IReadOnlyList<MusteriSatiri> SonListe => Listeler[^1].Satirlar;
        public MusteriKarti? SonKart => Kartlar.Count == 0 ? null : Kartlar[^1];

        public void MusterileriGoster(IReadOnlyList<MusteriSatiri> satirlar, int? seciliId) => Listeler.Add((satirlar, seciliId));

        public void KartiGoster(MusteriKarti? karti) => Kartlar.Add(karti);

        public void AramayiTemizle()
        {
            AramaTemizlendi++;
            AramaMetni = "";
        }

        public void HataGoster(string mesaj) => Hatalar.Add(mesaj);

        public bool OnayIste(string soru)
        {
            Onaylar.Add(soru);
            return OnayCevabi;
        }

        public int? MusteriFormunuAc(int? musteriId)
        {
            AcilanMusteriFormlari.Add(musteriId);
            return MusteriFormuIslemi(musteriId);
        }

        public int? CihazFormunuAc(int musteriId, int? cihazId)
        {
            AcilanCihazFormlari.Add((musteriId, cihazId));
            return CihazFormuIslemi(musteriId, cihazId);
        }
    }

    private sealed class EngelliAcikIsEmriSorgusu : IAcikIsEmriSorgusu
    {
        public Dictionary<int, int> Musteri { get; } = [];
        public Dictionary<int, int> Cihaz { get; } = [];
        public Func<Task>? Oncesi { get; set; }

        public Task<int> TeknisyeninAsync(int id, CancellationToken ct = default) => Task.FromResult(0);

        public async Task<int> MusterininAsync(int id, CancellationToken ct = default)
        {
            if (Oncesi is not null)
            {
                await Oncesi();
            }

            return Musteri.GetValueOrDefault(id);
        }

        public Task<int> CihazinAsync(int id, CancellationToken ct = default) => Task.FromResult(Cihaz.GetValueOrDefault(id));
    }

    private sealed class Ortam
    {
        public BellekMusteriDeposu Musteriler { get; } = new();
        public BellekCihazDeposu Cihazlar { get; } = new();
        public SahteIsEmriSorguDeposu IsEmirleri { get; } = new();
        public EngelliAcikIsEmriSorgusu Acik { get; } = new();
        public SahteGorunum Gorunum { get; } = new();
        public List<Exception> Gunluk { get; } = [];

        public MusteriSayfasiPresenter Presenter(Oturum? oturum = null) => new(
            Gorunum,
            new MusteriServisi(Musteriler),
            new CihazServisi(Cihazlar, Musteriler),
            new KayitDurumServisi(Musteriler, Cihazlar, Acik),
            new IsEmriSorguServisi(IsEmirleri),
            oturum ?? Resepsiyon,
            Gunluk.Add);
    }

    [Fact]
    public async Task Yukle_listsActiveCustomersOnlyByDefault()
    {
        var o = new Ortam();
        o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        o.Musteriler.Tohumla("Eski Müşteri", "5321110002", aktif: false);

        await o.Presenter().YukleAsync();

        var satir = Assert.Single(o.Gorunum.SonListe);
        Assert.Equal("Ayşe Kaya", satir.AdSoyad);
        Assert.Null(o.Gorunum.Listeler[^1].SeciliId);
    }

    [Fact]
    public async Task Ara_passiveToggleAndSearchTextAreApplied()
    {
        var o = new Ortam();
        o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        o.Musteriler.Tohumla("Ayhan Eski", "5321110002", aktif: false);
        o.Musteriler.Tohumla("Zeynep Demir", "5321110003");
        var presenter = o.Presenter();
        o.Gorunum.AramaMetni = "AY";
        o.Gorunum.PasifleriGoster = true;

        await presenter.AraAsync();

        Assert.Equal(["Ayhan Eski", "Ayşe Kaya"], o.Gorunum.SonListe.Select(s => s.AdSoyad).Order().ToArray());
        Assert.False(o.Gorunum.SonListe.Single(s => s.AdSoyad == "Ayhan Eski").Aktif);
    }

    [Fact]
    public async Task Ara_searchByPhoneFindsCustomer()
    {
        var o = new Ortam();
        o.Musteriler.Tohumla("Ayşe Kaya", "0532 111 00 01");
        o.Musteriler.Tohumla("Zeynep Demir", "0533 222 00 02");
        o.Gorunum.AramaMetni = "0533";

        await o.Presenter().AraAsync();

        Assert.Equal("Zeynep Demir", Assert.Single(o.Gorunum.SonListe).AdSoyad);
    }

    [Fact]
    public async Task Ara_selectionNoLongerInResults_clearsCard()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        o.Musteriler.Tohumla("Zeynep Demir", "5321110003");
        var presenter = o.Presenter();
        await presenter.YukleAsync();
        await presenter.MusteriSecildiAsync(ayse.Id);
        Assert.NotNull(o.Gorunum.SonKart);

        o.Gorunum.AramaMetni = "zeynep";
        await presenter.AraAsync();

        Assert.Null(o.Gorunum.SonKart);
        Assert.Null(o.Gorunum.Listeler[^1].SeciliId);
    }

    [Fact]
    public async Task Ara_selectionStillInResults_keepsSelection()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        o.Musteriler.Tohumla("Zeynep Demir", "5321110003");
        var presenter = o.Presenter();
        await presenter.YukleAsync();
        await presenter.MusteriSecildiAsync(ayse.Id);
        var kartSayisi = o.Gorunum.Kartlar.Count;

        o.Gorunum.AramaMetni = "ayşe";
        await presenter.AraAsync();

        Assert.Equal(ayse.Id, o.Gorunum.Listeler[^1].SeciliId);
        Assert.Equal(kartSayisi, o.Gorunum.Kartlar.Count); // kart boşuna yeniden çizilmez
    }

    [Fact]
    public async Task Ara_olderSlowSearchFinishingLate_doesNotOverwriteNewerResult()
    {
        var o = new Ortam();
        o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        o.Musteriler.Tohumla("Zeynep Demir", "5321110003");
        var engel = new TaskCompletionSource();
        var cagri = 0;
        o.Musteriler.AramaOncesi = () => ++cagri == 1 ? engel.Task : Task.CompletedTask;
        var presenter = o.Presenter();

        o.Gorunum.AramaMetni = "ayşe";
        var yavas = presenter.AraAsync();
        o.Gorunum.AramaMetni = "zeynep";
        await presenter.AraAsync();
        engel.SetResult();
        await yavas;

        Assert.Equal("Zeynep Demir", Assert.Single(o.Gorunum.SonListe).AdSoyad);
        Assert.Single(o.Gorunum.Listeler);
    }

    [Fact]
    public async Task Ara_failure_showsGenericMessageAndLogs()
    {
        var o = new Ortam();
        o.Musteriler.AramaHatasi = new InvalidOperationException("connection string Password=gizli");

        await o.Presenter().AraAsync();

        Assert.Equal([HataCevirici.BeklenmeyenHataMesaji], o.Gorunum.Hatalar);
        Assert.Single(o.Gunluk);
    }

    [Fact]
    public async Task MusteriSecildi_showsCardWithAllDevicesAndOnlyThatCustomersWorkOrders()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        var zeynep = o.Musteriler.Tohumla("Zeynep Demir", "5321110003");
        ayse.IletisimNotuGuncelle("ayse@ornek.com", "Akşam arayın");
        o.Cihazlar.Tohumla(new Telefon(ayse.Id, "Apple", "iPhone", "356938035643809", "490154203237518"));
        o.Cihazlar.Tohumla(new Bilgisayar(ayse.Id, "Lenovo", "T14", "PF1"), aktif: false);
        o.Cihazlar.Tohumla(new Telefon(zeynep.Id, "Samsung", "S21", "111111111111111"));
        o.IsEmirleri.SatirEkle(ayse.Id, "IE-1");
        o.IsEmirleri.SatirEkle(zeynep.Id, "IE-2");

        await o.Presenter().MusteriSecildiAsync(ayse.Id);

        var kart = o.Gorunum.SonKart!;
        Assert.Equal("Ayşe Kaya", kart.AdSoyad);
        Assert.Equal("ayse@ornek.com", kart.Eposta);
        Assert.Equal("Akşam arayın", kart.Not);
        Assert.Equal(2, kart.Cihazlar.Count);
        var telefon = kart.Cihazlar.Single(c => c.Tur == CihazTuru.Telefon);
        Assert.Equal("356938035643809 / 490154203237518", telefon.Imei);
        var pasif = kart.Cihazlar.Single(c => c.Tur == CihazTuru.Bilgisayar);
        Assert.False(pasif.Aktif);
        Assert.Equal("PF1", pasif.SeriNo);
        Assert.Equal("IE-1", Assert.Single(kart.IsEmirleri).IsEmriNo);
    }

    [Fact]
    public async Task MusteriSecildi_null_clearsCard()
    {
        var o = new Ortam();
        var presenter = o.Presenter();

        await presenter.MusteriSecildiAsync(null);

        Assert.Null(Assert.Single(o.Gorunum.Kartlar));
    }

    [Fact]
    public async Task MusteriSecildi_olderSlowLoadFinishingLate_doesNotReplaceNewerCard()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        var zeynep = o.Musteriler.Tohumla("Zeynep Demir", "5321110003");
        var engel = new TaskCompletionSource();
        o.Cihazlar.MusteriCihazlariOncesi = id => id == ayse.Id ? engel.Task : Task.CompletedTask;
        var presenter = o.Presenter();

        var yavas = presenter.MusteriSecildiAsync(ayse.Id);
        await presenter.MusteriSecildiAsync(zeynep.Id);
        engel.SetResult();
        await yavas;

        Assert.Equal("Zeynep Demir", Assert.Single(o.Gorunum.Kartlar)!.AdSoyad);
    }

    [Fact]
    public async Task MusteriSecildi_loadFailure_showsMessageAndClearsCard()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        o.Cihazlar.MusteriCihazlariOncesi = _ => throw new InvalidOperationException("db down");

        await o.Presenter().MusteriSecildiAsync(ayse.Id);

        Assert.Equal([HataCevirici.BeklenmeyenHataMesaji], o.Gorunum.Hatalar);
        Assert.Null(o.Gorunum.SonKart);
    }

    [Fact]
    public async Task YeniMusteri_saved_clearsSearchAndSelectsNewCustomer()
    {
        var o = new Ortam();
        o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        o.Gorunum.AramaMetni = "ayşe";
        o.Gorunum.MusteriFormuIslemi = _ => o.Musteriler.Tohumla("Zeynep Demir", "5321110003").Id;
        var presenter = o.Presenter();
        await presenter.YukleAsync();

        await presenter.YeniMusteriAsync();

        Assert.Equal([(int?)null], o.Gorunum.AcilanMusteriFormlari);
        Assert.Equal(1, o.Gorunum.AramaTemizlendi);
        Assert.Equal(2, o.Gorunum.SonListe.Count);
        var yeni = o.Gorunum.SonListe.Single(s => s.AdSoyad == "Zeynep Demir");
        Assert.Equal(yeni.Id, o.Gorunum.Listeler[^1].SeciliId);
        Assert.Equal("Zeynep Demir", o.Gorunum.SonKart!.AdSoyad);
    }

    [Fact]
    public async Task YeniMusteri_cancelled_changesNothing()
    {
        var o = new Ortam();
        o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        var presenter = o.Presenter();
        await presenter.YukleAsync();
        var listeSayisi = o.Gorunum.Listeler.Count;

        await presenter.YeniMusteriAsync(); // form null döner (vazgeçildi)

        Assert.Equal(listeSayisi, o.Gorunum.Listeler.Count);
        Assert.Equal(0, o.Gorunum.AramaTemizlendi);
        Assert.Empty(o.Gorunum.Kartlar);
    }

    [Fact]
    public async Task MusteriDuzenle_withoutSelection_doesNotOpenForm()
    {
        var o = new Ortam();

        await o.Presenter().MusteriDuzenleAsync();

        Assert.Empty(o.Gorunum.AcilanMusteriFormlari);
    }

    [Fact]
    public async Task MusteriDuzenle_saved_refreshesListAndCard()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        var presenter = o.Presenter();
        await presenter.YukleAsync();
        await presenter.MusteriSecildiAsync(ayse.Id);
        o.Gorunum.MusteriFormuIslemi = id =>
        {
            ayse.AdSoyadDegistir("Ayşe Yıldız");
            return id;
        };

        await presenter.MusteriDuzenleAsync();

        Assert.Equal([(int?)ayse.Id], o.Gorunum.AcilanMusteriFormlari);
        Assert.Equal("Ayşe Yıldız", o.Gorunum.SonListe.Single().AdSoyad);
        Assert.Equal("Ayşe Yıldız", o.Gorunum.SonKart!.AdSoyad);
    }

    [Fact]
    public async Task MusteriDurum_deactivate_asksConfirmationThenDeactivates()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        var presenter = o.Presenter();
        await presenter.YukleAsync();
        await presenter.MusteriSecildiAsync(ayse.Id);

        await presenter.MusteriDurumDegistirAsync();

        Assert.False(ayse.Aktif);
        Assert.Contains("Ayşe Kaya", Assert.Single(o.Gorunum.Onaylar));
        Assert.Empty(o.Gorunum.SonListe); // pasifler gizli
        Assert.Null(o.Gorunum.SonKart);
    }

    [Fact]
    public async Task MusteriDurum_deactivateDeclined_changesNothing()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        var presenter = o.Presenter();
        await presenter.YukleAsync();
        await presenter.MusteriSecildiAsync(ayse.Id);
        o.Gorunum.OnayCevabi = false;

        await presenter.MusteriDurumDegistirAsync();

        Assert.True(ayse.Aktif);
        Assert.Empty(o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task MusteriDurum_openWorkOrder_showsRuleMessageAndKeepsActive()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        o.Acik.Musteri[ayse.Id] = 2;
        var presenter = o.Presenter();
        await presenter.YukleAsync();
        await presenter.MusteriSecildiAsync(ayse.Id);

        await presenter.MusteriDurumDegistirAsync();

        Assert.True(ayse.Aktif);
        Assert.Contains("2 açık iş emri", Assert.Single(o.Gorunum.Hatalar));
        Assert.Empty(o.Gunluk);
    }

    [Fact]
    public async Task MusteriDurum_inactiveCustomer_reactivatesWithoutAsking()
    {
        var o = new Ortam();
        var eski = o.Musteriler.Tohumla("Eski Müşteri", "5321110002", aktif: false);
        o.Gorunum.PasifleriGoster = true;
        var presenter = o.Presenter();
        await presenter.YukleAsync();
        await presenter.MusteriSecildiAsync(eski.Id);

        await presenter.MusteriDurumDegistirAsync();

        Assert.True(eski.Aktif);
        Assert.Empty(o.Gorunum.Onaylar);
        Assert.True(o.Gorunum.SonKart!.Aktif);
        Assert.True(o.Gorunum.SonListe.Single().Aktif);
    }

    [Fact]
    public async Task MusteriDurum_technician_isRejectedByServiceAndMessageShown()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        var presenter = o.Presenter(Teknisyen);
        await presenter.MusteriSecildiAsync(ayse.Id);

        await presenter.MusteriDurumDegistirAsync();

        Assert.True(ayse.Aktif);
        Assert.Single(o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task MusteriDurum_secondCallWhileBusy_isIgnored()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        var presenter = o.Presenter();
        await presenter.MusteriSecildiAsync(ayse.Id);
        var engel = new TaskCompletionSource();
        o.Acik.Oncesi = () => engel.Task;

        var birinci = presenter.MusteriDurumDegistirAsync();
        var ikinci = presenter.MusteriDurumDegistirAsync();

        var biten = await Task.WhenAny(ikinci, Task.Delay(2000));
        Assert.Same(ikinci, biten);
        engel.SetResult();
        await birinci;

        Assert.Single(o.Gorunum.Onaylar);
    }

    [Fact]
    public async Task CihazEkle_opensFormForSelectedCustomerAndRefreshesCardWhenSaved()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        var presenter = o.Presenter();
        await presenter.MusteriSecildiAsync(ayse.Id);
        o.Gorunum.CihazFormuIslemi = (musteriId, _) => o.Cihazlar.Tohumla(new Telefon(musteriId, "Apple", "iPhone")).Id;

        await presenter.CihazEkleAsync();

        Assert.Equal([(ayse.Id, (int?)null)], o.Gorunum.AcilanCihazFormlari);
        Assert.Single(o.Gorunum.SonKart!.Cihazlar);
    }

    [Fact]
    public async Task CihazEkle_withoutSelection_doesNotOpenForm()
    {
        var o = new Ortam();

        await o.Presenter().CihazEkleAsync();

        Assert.Empty(o.Gorunum.AcilanCihazFormlari);
    }

    [Fact]
    public async Task CihazDuzenle_opensFormForThatDevice()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        var telefon = o.Cihazlar.Tohumla(new Telefon(ayse.Id, "Apple", "iPhone"));
        var presenter = o.Presenter();
        await presenter.MusteriSecildiAsync(ayse.Id);

        await presenter.CihazDuzenleAsync(telefon.Id);

        Assert.Equal([(ayse.Id, (int?)telefon.Id)], o.Gorunum.AcilanCihazFormlari);
    }

    [Fact]
    public async Task CihazDurum_deactivateAsksThenDeactivatesAndKeepsCardVisible()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        var telefon = o.Cihazlar.Tohumla(new Telefon(ayse.Id, "Apple", "iPhone"));
        var presenter = o.Presenter();
        await presenter.YukleAsync();
        await presenter.MusteriSecildiAsync(ayse.Id);

        await presenter.CihazDurumDegistirAsync(telefon.Id);

        Assert.False(telefon.Aktif);
        Assert.Contains("iPhone", Assert.Single(o.Gorunum.Onaylar));
        Assert.False(o.Gorunum.SonKart!.Cihazlar.Single().Aktif);
    }

    [Fact]
    public async Task CihazDurum_openWorkOrder_showsRuleMessage()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        var telefon = o.Cihazlar.Tohumla(new Telefon(ayse.Id, "Apple", "iPhone"));
        o.Acik.Cihaz[telefon.Id] = 1;
        var presenter = o.Presenter();
        await presenter.MusteriSecildiAsync(ayse.Id);

        await presenter.CihazDurumDegistirAsync(telefon.Id);

        Assert.True(telefon.Aktif);
        Assert.Contains("açık iş emri", Assert.Single(o.Gorunum.Hatalar));
    }

    [Fact]
    public async Task CihazDurum_inactiveDevice_reactivatesWithoutAsking()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        var telefon = o.Cihazlar.Tohumla(new Telefon(ayse.Id, "Apple", "iPhone"), aktif: false);
        var presenter = o.Presenter();
        await presenter.MusteriSecildiAsync(ayse.Id);

        await presenter.CihazDurumDegistirAsync(telefon.Id);

        Assert.True(telefon.Aktif);
        Assert.Empty(o.Gorunum.Onaylar);
        Assert.True(o.Gorunum.SonKart!.Cihazlar.Single().Aktif);
    }

    [Fact]
    public async Task Commands_releaseBusyFlagEvenOnFailure()
    {
        var o = new Ortam();
        var ayse = o.Musteriler.Tohumla("Ayşe Kaya", "5321110001");
        o.Acik.Musteri[ayse.Id] = 1;
        var presenter = o.Presenter();
        await presenter.MusteriSecildiAsync(ayse.Id);

        await presenter.MusteriDurumDegistirAsync();

        Assert.Equal([true, false], o.Gorunum.MesgulDegerleri);
    }
}
