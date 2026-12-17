using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Sunum;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application.Sunum;

public class IsEmriDetayPresenterTests
{
    private static readonly DateTime Simdi = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);
    private const int IsEmriId = 100;

    // Kullanıcı kimlikleri SahteKullaniciYonetimDeposu sırasıyla: 1 ayse (teknisyen), 2 pasif (teknisyen), 3 recep, 4 mehmet (teknisyen)
    private static readonly Oturum Teknisyen = new(1, "ayse", "ayse", Rol.Teknisyen);
    private static readonly Oturum BaskaTeknisyen = new(4, "mehmet", "mehmet", Rol.Teknisyen);
    private static readonly Oturum Resepsiyon = new(3, "recep", "recep", Rol.Resepsiyon);
    private static readonly Oturum Yonetici = new(10, "admin", "Admin", Rol.Yonetici);

    private sealed class SahteGorunum : IIsEmriDetayGorunumu
    {
        public string ArizaTespiti { get; set; } = "";
        public decimal? TahminiUcret { get; set; }
        public string? KilitNedeni { get; set; }
        public DurumGecisSecenegi? SeciliGecis { get; set; }
        public string? YoneticiNedeni { get; set; }
        public IsEmriSonucu? TeslimSonucu { get; set; }
        public MuayeneDegisikligi? Muayene { get; set; }

        public List<bool> MesgulDegerleri { get; } = [];
        public List<(IsEmriDetayi Detay, DetayEylemleri Eylemler, IReadOnlyList<GecmisSatiri> Gecmis)> Gosterimler { get; } = [];
        public List<string> Hatalar { get; } = [];
        public List<IReadOnlyList<string>> Uyarilar { get; } = [];
        public int Degisiklik { get; private set; }

        public bool Mesgul { set => MesgulDegerleri.Add(value); }

        public (IsEmriDetayi Detay, DetayEylemleri Eylemler, IReadOnlyList<GecmisSatiri> Gecmis) Son => Gosterimler[^1];

        public void DetayiGoster(IsEmriDetayi detay, DetayEylemleri eylemler, IReadOnlyList<GecmisSatiri> gecmis) =>
            Gosterimler.Add((detay, eylemler, gecmis));

        public void HataGoster(string mesaj) => Hatalar.Add(mesaj);

        public void UyariGoster(IReadOnlyList<string> uyarilar) => Uyarilar.Add(uyarilar);

        public void DegisiklikYapildi() => Degisiklik++;

        /// <summary>Kullanıcı, ekranda sunulan geçişlerden birini seçer.</summary>
        public void Sec(IsEmriDurumu hedef) => SeciliGecis = Son.Eylemler.Gecisler.Single(g => g.Hedef == hedef);
    }

    private sealed class SahteCalistirici(KilitliIsEmri kayit) : IKilitliIsEmriCalistirici
    {
        public int CagriSayisi { get; private set; }
        public Func<Task>? Oncesi { get; set; }
        public Exception? Hata { get; set; }

        public async Task<T> CalistirAsync<T>(int isEmriId, Func<KilitliIsEmri, T> islem, CancellationToken ct = default)
        {
            CagriSayisi++;
            if (Oncesi is not null)
            {
                await Oncesi();
            }

            if (Hata is not null)
            {
                throw Hata;
            }

            return islem(kayit);
        }
    }

    /// <summary>Okuma tarafı: canlı iş emrinden her seferinde yeniden üretilir (kaydedilen değişiklik yeniden yüklemede görünür).</summary>
    private sealed class CanliSorguDeposu(IsEmri isEmri, List<KullanilanParca> parcalar) : IIsEmriSorguDeposu
    {
        public int Sorgu { get; private set; }

        public Task<IsEmriHamSayfa> ListeleAsync(IsEmriListeSorgusu sorgu, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IsEmriDetayHam?> DetayGetirAsync(int isEmriId, CancellationToken ct = default)
        {
            Sorgu++;
            if (isEmriId != isEmri.Id)
            {
                return Task.FromResult<IsEmriDetayHam?>(null);
            }

            var gecmis = isEmri.DurumGecmisi
                .Select(g => new DurumGecmisiSatiri(g.EskiDurum, g.YeniDurum, "K" + g.KullaniciId, g.Tarih, g.YoneticiMudahalesi, g.Neden))
                .ToList();

            return Task.FromResult<IsEmriDetayHam?>(new IsEmriDetayHam(
                isEmri.Id, isEmri.IsEmriNo, isEmri.Durum, isEmri.Sonuc, isEmri.AcilisTarihi, isEmri.TeslimTarihi,
                10, "Ali Veli", "5321112233", 20, CihazTuru.Telefon, "Apple", "iPhone 13", null, null, null,
                isEmri.TeknisyenId, isEmri.TeknisyenId is null ? null : "T" + isEmri.TeknisyenId, "Recep",
                isEmri.ArizaSikayeti, isEmri.Aksesuarlar, isEmri.OnDurum, isEmri.KilitHesapOnayi, isEmri.VeriKaybiOnayi,
                isEmri.ArizaTespiti, isEmri.TahminiUcret, isEmri.MuayeneUcretiAlinir, isEmri.MuayeneUcreti,
                null, null, parcalar.Sum(p => p.Tutar), 0m, 0m, 0m, gecmis));
        }
    }

    private sealed class KullaniciDeposuKoprusu(SahteKullaniciYonetimDeposu depo) : IKullaniciDeposu
    {
        public Task<Kullanici?> IdIleBulAsync(int id, CancellationToken ct = default) => depo.GetByIdAsync(id, ct);

        public Task<Kullanici?> KullaniciAdiylaBulAsync(string ad, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class Ortam
    {
        public SahteGorunum Gorunum { get; } = new();
        public IsEmri IsEmri { get; }
        public SahteCalistirici Calistirici { get; }
        public List<Exception> Gunluk { get; } = [];
        public IsEmriDetayPresenter Presenter { get; }

        public Ortam(Oturum oturum, IsEmriDurumu durum = IsEmriDurumu.Beklemede, int? teknisyenId = 1, decimal parcaTutari = 0m, int isEmriId = IsEmriId)
        {
            IsEmri = IsEmri.Ac("2026-000100", 20, 3, "Ekran kırık", true, true, 0m, false, Simdi.AddDays(-2));
            IdAta(IsEmri, IsEmriId);
            if (teknisyenId is { } t)
            {
                IsEmri.TeknisyenAta(t);
            }

            var parcalar = new List<KullanilanParca>();
            if (parcaTutari > 0)
            {
                parcalar.Add(KullanilanParca.Ekle(IsEmri, new Parca("Ekran", "Ekran", parcaTutari, 1, 90), 1, Simdi.AddDays(-1)));
            }

            Duruma(IsEmri, durum);

            var kullanicilar = new SahteKullaniciYonetimDeposu();
            kullanicilar.Tohumla("ayse", Rol.Teknisyen);
            kullanicilar.Tohumla("pasif", Rol.Teknisyen, aktif: false);
            kullanicilar.Tohumla("recep", Rol.Resepsiyon);
            kullanicilar.Tohumla("mehmet", Rol.Teknisyen);

            Calistirici = new SahteCalistirici(new KilitliIsEmri(IsEmri, parcalar, [], []));
            var zaman = new SabitZaman(Simdi);
            var islem = new IsEmriIslemServisi(Calistirici, new KullaniciDeposuKoprusu(kullanicilar), zaman);
            var yonetim = new KullaniciYonetimServisi(kullanicilar, new SahteAcikIsEmriSorgusu(), new SahteOzetleyici());
            Presenter = new IsEmriDetayPresenter(
                Gorunum, isEmriId, new IsEmriSorguServisi(new CanliSorguDeposu(IsEmri, parcalar)), islem, yonetim, oturum, Gunluk.Add);
        }

        private static void Duruma(IsEmri isEmri, IsEmriDurumu durum)
        {
            if (durum == IsEmriDurumu.Beklemede)
            {
                return;
            }

            var sonuc = durum == IsEmriDurumu.TeslimEdildi ? IsEmriSonucu.Onarildi : (IsEmriSonucu?)null;
            isEmri.DurumDegistir(durum, Rol.Yonetici, 10, Simdi.AddDays(-1), "kurulum", sonuc, durum == IsEmriDurumu.TeslimEdildi ? 0m : null);
        }
    }

    // ---------- Yukle ----------

    [Fact]
    public async Task Yukle_manager_showsDetailTechniciansAndDefinedBeforeInterventionTransitions()
    {
        var o = new Ortam(Yonetici);

        await o.Presenter.YukleAsync();

        var (detay, eylemler, _) = Assert.Single(o.Gorunum.Gosterimler);
        Assert.Equal("2026-000100", detay.IsEmriNo);
        Assert.Equal(["ayse", "mehmet"], eylemler.AtanabilirTeknisyenler!.Select(t => t.AdSoyad)); // pasif yok
        var tanimli = eylemler.Gecisler.TakeWhile(g => !g.NedenGerekli).Select(g => g.Hedef).Order().ToList();
        Assert.Equal([IsEmriDurumu.Incelemede, IsEmriDurumu.Iptal], tanimli);
        Assert.All(eylemler.Gecisler.Skip(2), g => Assert.True(g.NedenGerekli));
        Assert.Equal(8, eylemler.Gecisler.Count); // 2 tanımlı + 6 müdahale
    }

    [Fact]
    public async Task Yukle_receptionist_canAssignAndOnlyCancelPendingOrder()
    {
        var o = new Ortam(Resepsiyon);

        await o.Presenter.YukleAsync();

        var e = o.Gorunum.Son.Eylemler;
        Assert.NotNull(e.AtanabilirTeknisyenler);
        Assert.Equal([IsEmriDurumu.Iptal], e.Gecisler.Select(g => g.Hedef));
        Assert.False(e.TespitDuzenlenebilir);
    }

    [Fact]
    public async Task Yukle_assignedTechnician_cannotAssignButCanEnterFindingsAfterInspectionStarts()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Incelemede);

        await o.Presenter.YukleAsync();

        var e = o.Gorunum.Son.Eylemler;
        Assert.Null(e.AtanabilirTeknisyenler);
        Assert.True(e.TespitDuzenlenebilir);
        Assert.False(e.TespitKilitNedeniGerekli);
        Assert.Equal([IsEmriDurumu.OnayBekliyor, IsEmriDurumu.Onarilamadi], e.Gecisler.Select(g => g.Hedef).Order());
    }

    [Fact]
    public async Task Yukle_technicianOnClosedOwnOrder_cannotEditFindingsNorIsAskedForLockReason()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Onarilamadi);

        await o.Presenter.YukleAsync();

        Assert.False(o.Gorunum.Son.Eylemler.TespitDuzenlenebilir);
        Assert.False(o.Gorunum.Son.Eylemler.TespitKilitNedeniGerekli);
    }

    [Fact]
    public async Task Yukle_findingsNotEditableWhilePending()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Beklemede);

        await o.Presenter.YukleAsync();

        Assert.False(o.Gorunum.Son.Eylemler.TespitDuzenlenebilir);
        Assert.Equal([IsEmriDurumu.Incelemede], o.Gorunum.Son.Eylemler.Gecisler.Select(g => g.Hedef));
    }

    [Fact]
    public async Task Yukle_technicianOnSomeoneElsesOrder_showsErrorAndNothingElse()
    {
        var o = new Ortam(BaskaTeknisyen, IsEmriDurumu.Incelemede);

        await o.Presenter.YukleAsync();

        Assert.Empty(o.Gorunum.Gosterimler);
        Assert.Equal(["Teknisyen yalnızca kendisine atanan iş emrini görebilir."], o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task Yukle_missingOrder_showsNotFound()
    {
        var o = new Ortam(Yonetici, isEmriId: 999);

        await o.Presenter.YukleAsync();

        Assert.Equal(["İş emri bulunamadı."], o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task Yukle_deliveredOrder_receptionHasNoActions_managerEditsFindingsOnlyWithReason()
    {
        var resp = new Ortam(Resepsiyon, IsEmriDurumu.TeslimEdildi);
        var yon = new Ortam(Yonetici, IsEmriDurumu.TeslimEdildi);

        await resp.Presenter.YukleAsync();
        await yon.Presenter.YukleAsync();

        Assert.Empty(resp.Gorunum.Son.Eylemler.Gecisler);
        Assert.Null(resp.Gorunum.Son.Eylemler.AtanabilirTeknisyenler);
        Assert.False(resp.Gorunum.Son.Eylemler.TespitDuzenlenebilir);
        Assert.Null(yon.Gorunum.Son.Eylemler.AtanabilirTeknisyenler);
        Assert.True(yon.Gorunum.Son.Eylemler.TespitDuzenlenebilir);
        Assert.True(yon.Gorunum.Son.Eylemler.TespitKilitNedeniGerekli);
    }

    [Fact]
    public async Task Yukle_historyRowsAreFormattedOldestFirst()
    {
        var o = new Ortam(Yonetici, IsEmriDurumu.Hazir);

        await o.Presenter.YukleAsync();

        var gecmis = o.Gorunum.Son.Gecmis;
        Assert.Equal(2, gecmis.Count);
        Assert.Equal("Açıldı → Beklemede", gecmis[0].Gecis);
        Assert.Equal("K3", gecmis[0].Kullanici);
        Assert.False(gecmis[0].YoneticiMudahalesi);
        Assert.Null(gecmis[0].Neden);
        Assert.Equal("Beklemede → Hazır", gecmis[1].Gecis);
        Assert.Equal("K10", gecmis[1].Kullanici);
        Assert.True(gecmis[1].YoneticiMudahalesi);
        Assert.Equal("kurulum", gecmis[1].Neden);
        Assert.Equal(Gosterim.Tarih(Simdi.AddDays(-1)), gecmis[1].Tarih);
    }

    [Fact]
    public async Task Yukle_transitionFlags_resultAndInspectionFee()
    {
        var hazir = new Ortam(Resepsiyon, IsEmriDurumu.Hazir);
        var onarimdaYon = new Ortam(Yonetici, IsEmriDurumu.Onarimda);

        await hazir.Presenter.YukleAsync();
        await onarimdaYon.Presenter.YukleAsync();

        var teslim = Assert.Single(hazir.Gorunum.Son.Eylemler.Gecisler);
        Assert.Equal(IsEmriDurumu.TeslimEdildi, teslim.Hedef);
        Assert.False(teslim.NedenGerekli); // bakiye 0
        Assert.False(teslim.SonucGerekli); // Hazır → Onarıldı kendiliğinden

        var gecisler = onarimdaYon.Gorunum.Son.Eylemler.Gecisler;
        var yonTeslim = gecisler.Single(g => g.Hedef == IsEmriDurumu.TeslimEdildi);
        Assert.True(yonTeslim.NedenGerekli); // tanımsız geçiş
        Assert.True(yonTeslim.SonucGerekli);
        Assert.True(gecisler.Single(g => g.Hedef == IsEmriDurumu.Iptal).MuayeneDegisebilir);
        Assert.True(gecisler.Single(g => g.Hedef == IsEmriDurumu.Onarilamadi).MuayeneDegisebilir);
        Assert.False(gecisler.Single(g => g.Hedef == IsEmriDurumu.Hazir).MuayeneDegisebilir);
    }

    [Fact]
    public async Task Yukle_deliveryWithBalance_managerMustGiveReasonEvenFromReady()
    {
        var o = new Ortam(Yonetici, IsEmriDurumu.Hazir, parcaTutari: 500m);

        await o.Presenter.YukleAsync();

        var teslim = o.Gorunum.Son.Eylemler.Gecisler.Single(g => g.Hedef == IsEmriDurumu.TeslimEdildi);
        Assert.True(teslim.NedenGerekli);
        Assert.False(teslim.SonucGerekli);
        Assert.Equal(500m, o.Gorunum.Son.Detay.Bakiye);
    }

    // ---------- Teknisyen atama ----------

    [Fact]
    public async Task TeknisyenAta_receptionist_assignsReloadsAndNotifiesChange()
    {
        var o = new Ortam(Resepsiyon, teknisyenId: null);
        await o.Presenter.YukleAsync();

        await o.Presenter.TeknisyenAtaAsync(4);

        Assert.Equal(4, o.IsEmri.TeknisyenId);
        Assert.Equal(4, o.Gorunum.Son.Detay.TeknisyenId);
        Assert.Equal(1, o.Gorunum.Degisiklik);
        Assert.Empty(o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task TeknisyenAta_inactiveTechnician_showsErrorAndKeepsAssignment()
    {
        var o = new Ortam(Resepsiyon, teknisyenId: 1);
        await o.Presenter.YukleAsync();

        await o.Presenter.TeknisyenAtaAsync(2);

        Assert.Equal(["Pasif kullanıcı atanamaz."], o.Gorunum.Hatalar);
        Assert.Equal(1, o.IsEmri.TeknisyenId);
        Assert.Equal(0, o.Gorunum.Degisiklik);
    }

    [Fact]
    public async Task TeknisyenAta_technician_isRefusedWithoutTouchingTheOrder()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Incelemede, teknisyenId: 1);
        await o.Presenter.YukleAsync();

        await o.Presenter.TeknisyenAtaAsync(4);

        Assert.Equal(["Bu iş emrine teknisyen atayamazsınız."], o.Gorunum.Hatalar);
        Assert.Equal(1, o.IsEmri.TeknisyenId);
        Assert.Equal(0, o.Calistirici.CagriSayisi);
    }

    // ---------- Arıza tespiti ----------

    [Fact]
    public async Task TespitKaydet_assignedTechnician_savesFindingAndEstimateThenReloads()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Incelemede);
        await o.Presenter.YukleAsync();
        o.Gorunum.ArizaTespiti = "Ekran paneli değişmeli";
        o.Gorunum.TahminiUcret = 2500m;

        await o.Presenter.TespitKaydetAsync();

        Assert.Equal("Ekran paneli değişmeli", o.IsEmri.ArizaTespiti);
        Assert.Equal(2500m, o.IsEmri.TahminiUcret);
        Assert.Equal("Ekran paneli değişmeli", o.Gorunum.Son.Detay.ArizaTespiti);
        Assert.Equal(1, o.Gorunum.Degisiklik);
    }

    [Fact]
    public async Task TespitKaydet_whilePending_showsDomainMessage()
    {
        var o = new Ortam(Yonetici, IsEmriDurumu.Beklemede);
        await o.Presenter.YukleAsync();
        o.Gorunum.ArizaTespiti = "x";

        await o.Presenter.TespitKaydetAsync();

        Assert.Equal(["Arıza tespiti, iş emri incelemeye alındıktan sonra girilebilir."], o.Gorunum.Hatalar);
        Assert.Null(o.IsEmri.ArizaTespiti);
    }

    [Fact]
    public async Task TespitKaydet_closedOrder_managerNeedsReason_receptionistIsRefused()
    {
        var yon = new Ortam(Yonetici, IsEmriDurumu.Iptal);
        var resp = new Ortam(Resepsiyon, IsEmriDurumu.Iptal);
        await yon.Presenter.YukleAsync();
        await resp.Presenter.YukleAsync();
        yon.Gorunum.ArizaTespiti = "Düzeltme";
        resp.Gorunum.ArizaTespiti = "Düzeltme";

        await yon.Presenter.TespitKaydetAsync();
        Assert.Equal(["Kilitli iş emrini değiştirmek için neden girilmelidir."], yon.Gorunum.Hatalar);

        yon.Gorunum.KilitNedeni = "Yanlış girilmişti";
        await yon.Presenter.TespitKaydetAsync();
        Assert.Equal("Düzeltme", yon.IsEmri.ArizaTespiti);

        await resp.Presenter.TespitKaydetAsync();
        Assert.Single(resp.Gorunum.Hatalar);
        Assert.Null(resp.IsEmri.ArizaTespiti);
    }

    // ---------- Durum değiştirme ----------

    [Fact]
    public async Task DurumDegistir_technicianStartsInspection_updatesStatusHistoryAndNotifies()
    {
        var o = new Ortam(Teknisyen);
        await o.Presenter.YukleAsync();
        o.Gorunum.Sec(IsEmriDurumu.Incelemede);

        await o.Presenter.DurumDegistirAsync();

        Assert.Equal(IsEmriDurumu.Incelemede, o.IsEmri.Durum);
        Assert.Equal(IsEmriDurumu.Incelemede, o.Gorunum.Son.Detay.Durum);
        Assert.Equal(2, o.Gorunum.Son.Gecmis.Count);
        Assert.Equal("Beklemede → İncelemede", o.Gorunum.Son.Gecmis[1].Gecis);
        Assert.Equal(1, o.Gorunum.Degisiklik);
        Assert.Empty(o.Gorunum.Hatalar);
        Assert.Empty(o.Gorunum.Uyarilar);
    }

    [Fact]
    public async Task DurumDegistir_withoutSelection_asksToChooseAndDoesNothing()
    {
        var o = new Ortam(Teknisyen);
        await o.Presenter.YukleAsync();

        await o.Presenter.DurumDegistirAsync();

        Assert.Equal(["Geçiş seçin."], o.Gorunum.Hatalar);
        Assert.Equal(0, o.Calistirici.CagriSayisi);
    }

    [Fact]
    public async Task DurumDegistir_viewSpoofsTransitionNotOffered_isRejectedBeforeReachingService()
    {
        var o = new Ortam(Resepsiyon);
        await o.Presenter.YukleAsync();
        o.Gorunum.SeciliGecis = new DurumGecisSecenegi(IsEmriDurumu.Hazir, "Hazır", false, false, false);

        await o.Presenter.DurumDegistirAsync();

        Assert.Equal(["Bu geçiş şu an yapılamaz."], o.Gorunum.Hatalar);
        Assert.Equal(IsEmriDurumu.Beklemede, o.IsEmri.Durum);
        Assert.Equal(0, o.Calistirici.CagriSayisi);
    }

    [Fact]
    public async Task DurumDegistir_managerIntervention_requiresReasonThenRecordsIt()
    {
        var o = new Ortam(Yonetici);
        await o.Presenter.YukleAsync();
        o.Gorunum.Sec(IsEmriDurumu.Hazir);

        await o.Presenter.DurumDegistirAsync();
        Assert.Equal(["Bu geçiş tanımlı değil; yönetici müdahalesi için neden girilmelidir."], o.Gorunum.Hatalar);
        Assert.Equal(IsEmriDurumu.Beklemede, o.IsEmri.Durum);

        o.Gorunum.YoneticiNedeni = "Cihaz hazır, kayıt atlanmış";
        await o.Presenter.DurumDegistirAsync();

        Assert.Equal(IsEmriDurumu.Hazir, o.IsEmri.Durum);
        var son = o.Gorunum.Son.Gecmis[^1];
        Assert.True(son.YoneticiMudahalesi);
        Assert.Equal("Cihaz hazır, kayıt atlanmış", son.Neden);
    }

    [Fact]
    public async Task DurumDegistir_reasonIsIgnoredForDefinedTransitions()
    {
        var o = new Ortam(Teknisyen);
        await o.Presenter.YukleAsync();
        o.Gorunum.Sec(IsEmriDurumu.Incelemede);
        o.Gorunum.YoneticiNedeni = "gereksiz";

        await o.Presenter.DurumDegistirAsync();

        var son = o.Gorunum.Son.Gecmis[^1];
        Assert.False(son.YoneticiMudahalesi);
        Assert.Null(son.Neden);
    }

    [Fact]
    public async Task DurumDegistir_deliverFromReadyWithZeroBalance_setsOutcomeAndDeliveryDate()
    {
        var o = new Ortam(Resepsiyon, IsEmriDurumu.Hazir);
        await o.Presenter.YukleAsync();
        o.Gorunum.Sec(IsEmriDurumu.TeslimEdildi);

        await o.Presenter.DurumDegistirAsync();

        Assert.Equal(IsEmriDurumu.TeslimEdildi, o.IsEmri.Durum);
        Assert.Equal(IsEmriSonucu.Onarildi, o.Gorunum.Son.Detay.Sonuc);
        Assert.NotNull(o.Gorunum.Son.Detay.TeslimTarihi);
    }

    [Fact]
    public async Task DurumDegistir_deliverWithBalance_receptionistRefused_managerNeedsReason()
    {
        var resp = new Ortam(Resepsiyon, IsEmriDurumu.Hazir, parcaTutari: 500m);
        var yon = new Ortam(Yonetici, IsEmriDurumu.Hazir, parcaTutari: 500m);
        await resp.Presenter.YukleAsync();
        await yon.Presenter.YukleAsync();
        resp.Gorunum.Sec(IsEmriDurumu.TeslimEdildi);
        yon.Gorunum.Sec(IsEmriDurumu.TeslimEdildi);

        await resp.Presenter.DurumDegistirAsync();
        Assert.Equal(["Bakiye kapanmadan teslim edilemez; yalnızca yönetici neden girerek teslim edebilir."], resp.Gorunum.Hatalar);
        Assert.Equal(IsEmriDurumu.Hazir, resp.IsEmri.Durum);

        await yon.Presenter.DurumDegistirAsync();
        Assert.Equal(["Bakiyeli teslim için yönetici müdahalesi nedeni girilmelidir."], yon.Gorunum.Hatalar);

        yon.Gorunum.YoneticiNedeni = "Müşteri yarın ödeyecek";
        await yon.Presenter.DurumDegistirAsync();
        Assert.Equal(IsEmriDurumu.TeslimEdildi, yon.IsEmri.Durum);
        Assert.Equal(500m, yon.Gorunum.Son.Detay.Bakiye);
    }

    [Fact]
    public async Task DurumDegistir_managerDeliversFromRepairWithChosenOutcome()
    {
        var o = new Ortam(Yonetici, IsEmriDurumu.Onarimda);
        await o.Presenter.YukleAsync();
        o.Gorunum.Sec(IsEmriDurumu.TeslimEdildi);
        o.Gorunum.YoneticiNedeni = "Müşteri bekletmeden aldı";
        o.Gorunum.TeslimSonucu = IsEmriSonucu.Onarilamadi;

        await o.Presenter.DurumDegistirAsync();

        Assert.Equal(IsEmriSonucu.Onarilamadi, o.IsEmri.Sonuc);
    }

    [Fact]
    public async Task DurumDegistir_cancelWithPartsAndInspectionFee_showsWarningAndAppliesFee()
    {
        var o = new Ortam(Resepsiyon, IsEmriDurumu.Onarimda, parcaTutari: 800m);
        await o.Presenter.YukleAsync();
        o.Gorunum.Sec(IsEmriDurumu.Iptal);
        o.Gorunum.Muayene = new MuayeneDegisikligi(150m, true);

        await o.Presenter.DurumDegistirAsync();

        Assert.Equal(IsEmriDurumu.Iptal, o.IsEmri.Durum);
        Assert.Equal(150m, o.IsEmri.MuayeneUcreti);
        Assert.Equal(150m, o.Gorunum.Son.Detay.Toplam);
        var uyari = Assert.Single(Assert.Single(o.Gorunum.Uyarilar));
        Assert.Contains("1 parça kalemi", uyari);
    }

    [Fact]
    public async Task DurumDegistir_inspectionFeeIsNotSentForOtherTransitions()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Onarimda);
        await o.Presenter.YukleAsync();
        o.Gorunum.Sec(IsEmriDurumu.Hazir);
        o.Gorunum.Muayene = new MuayeneDegisikligi(150m, true); // ekranda kalmış eski giriş

        await o.Presenter.DurumDegistirAsync();

        Assert.Empty(o.Gorunum.Hatalar);
        Assert.Equal(IsEmriDurumu.Hazir, o.IsEmri.Durum);
        Assert.Equal(0m, o.IsEmri.MuayeneUcreti);
    }

    [Fact]
    public async Task DurumDegistir_deliveryOutcomeIsNotSentWhenNotNeeded()
    {
        var o = new Ortam(Resepsiyon, IsEmriDurumu.Hazir);
        await o.Presenter.YukleAsync();
        o.Gorunum.Sec(IsEmriDurumu.TeslimEdildi);
        o.Gorunum.TeslimSonucu = IsEmriSonucu.Iptal; // kalıntı; Hazır'dan Onarıldı olmalı

        await o.Presenter.DurumDegistirAsync();

        Assert.Equal(IsEmriSonucu.Onarildi, o.IsEmri.Sonuc);
    }

    // ---------- Ortak davranış ----------

    [Fact]
    public async Task Command_doubleClickWhileRunning_runsOnce()
    {
        var o = new Ortam(Teknisyen);
        await o.Presenter.YukleAsync();
        o.Gorunum.Sec(IsEmriDurumu.Incelemede);
        var kapi = new TaskCompletionSource();
        o.Calistirici.Oncesi = () => kapi.Task;

        var ilk = o.Presenter.DurumDegistirAsync();
        var ikinci = o.Presenter.DurumDegistirAsync();
        await Task.WhenAny(ikinci, Task.Delay(500)); // korumasızsa ikinci çağrı kapıda bekler; test kilitlenmesin diye süreli bekle
        kapi.SetResult();
        await ilk;
        await ikinci;

        Assert.Equal(1, o.Calistirici.CagriSayisi);
        Assert.Equal(1, o.Gorunum.Degisiklik);
        Assert.Equal([true, false], o.Gorunum.MesgulDegerleri.Skip(o.Gorunum.MesgulDegerleri.Count - 2));
    }

    [Fact]
    public async Task Command_releasesBusyFlagAfterError()
    {
        var o = new Ortam(Yonetici);
        await o.Presenter.YukleAsync();
        o.Gorunum.Sec(IsEmriDurumu.Hazir); // neden yok → domain hatası

        await o.Presenter.DurumDegistirAsync();
        await o.Presenter.DurumDegistirAsync();

        Assert.Equal(2, o.Calistirici.CagriSayisi);
        Assert.False(o.Gorunum.MesgulDegerleri[^1]);
    }

    [Fact]
    public async Task Command_unexpectedFailure_showsGenericMessageAndLogs_domainRuleDoesNot()
    {
        var o = new Ortam(Teknisyen);
        await o.Presenter.YukleAsync();
        o.Gorunum.Sec(IsEmriDurumu.Incelemede);
        o.Calistirici.Hata = new InvalidOperationException("bağlantı: gizli-ayrıntı");

        await o.Presenter.DurumDegistirAsync();

        var mesaj = Assert.Single(o.Gorunum.Hatalar);
        Assert.DoesNotContain("gizli-ayrıntı", mesaj);
        Assert.Single(o.Gunluk);

        o.Gorunum.Hatalar.Clear();
        o.Gunluk.Clear();
        o.Calistirici.Hata = new DomainKuraliException("kural");
        await o.Presenter.DurumDegistirAsync();
        Assert.Equal(["kural"], o.Gorunum.Hatalar);
        Assert.Empty(o.Gunluk);
    }
}
