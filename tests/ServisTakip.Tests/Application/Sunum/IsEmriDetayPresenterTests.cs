using ServisTakip.Application.Ai;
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
        public string? KalemKilitNedeni { get; set; }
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
    private sealed class CanliSorguDeposu(
        IsEmri isEmri, List<KullanilanParca> parcalar, List<IsEmriHizmeti> hizmetler, List<Odeme> odemeler,
        SahteParcaKatalogu parcaKatalogu, SahteHizmetKatalogu hizmetKatalogu) : IIsEmriSorguDeposu
    {
        public Task<IsEmriHamSayfa> ListeleAsync(IsEmriListeSorgusu sorgu, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<IsEmriDetayHam?> DetayGetirAsync(int isEmriId, CancellationToken ct = default)
        {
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
                null, null,
                [.. parcalar.Select(p => new ParcaSatiri(p.Id, p.ParcaId, parcaKatalogu.Liste.Single(x => x.Id == p.ParcaId).Ad, p.Adet, p.BirimFiyat, p.GarantiGun, p.EklenmeTarihi))],
                [.. hizmetler.Select(h => new HizmetSatiri(h.Id, h.HizmetKalemiId, hizmetKatalogu.Liste.Single(x => x.Id == h.HizmetKalemiId).Ad, h.Ucret, h.GarantiGun, h.EklenmeTarihi))],
                [.. odemeler.Select(o => new OdemeSatiri(o.Id, o.Tur, o.Yontem, o.Tutar, o.Tarih, "K" + o.KullaniciId, o.Not))],
                gecmis,
                isEmri.AiSonucDurumu, isEmri.AiOnerilenKategoriId, isEmri.OnayliKategoriId));
        }
    }

    /// <summary>Yazma tarafı: kilitli iş emrinin listelerini canlı değiştirir (kimlik atar), stoku sayar.</summary>
    private sealed class CanliKayitlar(
        List<KullanilanParca> parcalar, List<IsEmriHizmeti> hizmetler, List<Odeme> odemeler,
        SahteParcaKatalogu parcaKatalogu, SahteHizmetKatalogu hizmetKatalogu) : IKilitliKayitlar
    {
        private int _sonId = 1000;

        public Dictionary<int, int> Stoklar { get; } = parcaKatalogu.Liste.ToDictionary(p => p.Id, p => p.StokMiktari);

        public Parca? ParcaKilitleVeGetir(int parcaId) => parcaKatalogu.Liste.SingleOrDefault(p => p.Id == parcaId);

        public bool StokDus(int parcaId, int adet)
        {
            if (Stoklar[parcaId] < adet) { return false; }
            Stoklar[parcaId] -= adet;
            return true;
        }

        public void StokArttir(int parcaId, int adet) => Stoklar[parcaId] += adet;

        public void Ekle(KullanilanParca satir) { IdAta(satir, ++_sonId); parcalar.Add(satir); }

        public void Ekle(StokHareketi hareket)
        {
        }

        public void Kaldir(KullanilanParca satir) => parcalar.Remove(satir);

        public HizmetKalemi? HizmetKalemiGetir(int hizmetKalemiId) => hizmetKatalogu.Liste.SingleOrDefault(h => h.Id == hizmetKalemiId);

        public void Ekle(IsEmriHizmeti satir) { IdAta(satir, ++_sonId); hizmetler.Add(satir); }

        public void Kaldir(IsEmriHizmeti satir) => hizmetler.Remove(satir);

        public void Ekle(Odeme odeme) { IdAta(odeme, ++_sonId); odemeler.Add(odeme); }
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
        public CanliKayitlar Kayitlar { get; }
        public List<KullanilanParca> Parcalar { get; } = [];
        public List<IsEmriHizmeti> Hizmetler { get; } = [];
        public List<Odeme> Odemeler { get; } = [];
        public SahteParcaKatalogu ParcaKatalogu { get; } = new();
        public SahteHizmetKatalogu HizmetKatalogu { get; } = new();
        public SahteKategoriKatalogu Kategoriler { get; } = new();
        public SahteKategoriParcaEslemeleri Eslemeler { get; } = new();
        public SahteAiSaglayici Ai { get; } = new();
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

            // Katalog: 1 Ekran (stok 5), 2 Pil (stok 0), 3 Eski kasa (pasif); hizmet 1 İşçilik 300 ₺ / 30 gün, 2 Eski (pasif)
            var ekran = ParcaKatalogu.Tohumla("Ekran", parcaTutari > 0 ? parcaTutari : 1000m, stok: 5);
            ParcaKatalogu.Tohumla("Pil", 300m, stok: 0);
            ParcaKatalogu.Tohumla("Eski kasa", 50m, stok: 1, aktif: false);
            HizmetKatalogu.Tohumla("İşçilik", 300m, 30);
            HizmetKatalogu.Tohumla("Eski hizmet", 10m, aktif: false);

            if (parcaTutari > 0)
            {
                var satir = KullanilanParca.Ekle(IsEmri, ekran, 1, Simdi.AddDays(-1));
                IdAta(satir, 900);
                Parcalar.Add(satir);
            }

            // Kategoriler: 1 Ekran (3 saat; LCD, Cam), 2 Batarya (1 saat), 3 Eski (pasif)
            var ekranKategorisi = Kategoriler.Tohumla("Ekran", 3);
            Kategoriler.Tohumla("Batarya", 1);
            Kategoriler.Tohumla("Eski", aktif: false);
            Eslemeler.Tohumla(ekranKategorisi.Id, "LCD");
            Eslemeler.Tohumla(ekranKategorisi.Id, "Cam");

            Duruma(IsEmri, durum);

            var kullanicilar = new SahteKullaniciYonetimDeposu();
            kullanicilar.Tohumla("ayse", Rol.Teknisyen);
            kullanicilar.Tohumla("pasif", Rol.Teknisyen, aktif: false);
            kullanicilar.Tohumla("recep", Rol.Resepsiyon);
            kullanicilar.Tohumla("mehmet", Rol.Teknisyen);

            Kayitlar = new CanliKayitlar(Parcalar, Hizmetler, Odemeler, ParcaKatalogu, HizmetKatalogu);
            Calistirici = new SahteCalistirici(new KilitliIsEmri(IsEmri, Parcalar, Hizmetler, Odemeler, Kayitlar));
            var zaman = new SabitZaman(Simdi);
            var islem = new IsEmriIslemServisi(Calistirici, new KullaniciDeposuKoprusu(kullanicilar), zaman);
            var yonetim = new KullaniciYonetimServisi(kullanicilar, new SahteAcikIsEmriSorgusu(), new SahteOzetleyici());
            Presenter = new IsEmriDetayPresenter(
                Gorunum, isEmriId,
                new IsEmriSorguServisi(new CanliSorguDeposu(IsEmri, Parcalar, Hizmetler, Odemeler, ParcaKatalogu, HizmetKatalogu)),
                islem,
                new ParcaKullanimServisi(Calistirici, zaman),
                new HizmetKullanimServisi(Calistirici, zaman),
                new OdemeServisi(Calistirici, zaman),
                new KalemSecenekleriServisi(ParcaKatalogu, HizmetKatalogu),
                new AiOneriServisi(new ArizaSiniflandirmaServisi(Ai), Kategoriler, Calistirici),
                new KategoriBilgiServisi(Kategoriler, Eslemeler),
                yonetim, oturum, Gunluk.Add);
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
        Assert.False(e.TespitIpucuGoster); // Resepsiyon'a "düzenlenemez" ipucu gösterilmez; alan yalnızca okunur
    }

    [Fact]
    public async Task Yukle_technician_stillGetsFindingsHintWhenFieldIsClosed()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Beklemede);

        await o.Presenter.YukleAsync();

        Assert.True(o.Gorunum.Son.Eylemler.TespitIpucuGoster);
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
        Assert.Equal(["Kalan bakiye ödenmeden teslim edilemez. Önce Ödemeler sekmesinden kalan tutarı tahsil edin."], resp.Gorunum.Hatalar);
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

    // ---------- Parça, hizmet, ödeme eylemleri (P3, P4, H2, O3) ----------

    [Fact]
    public async Task Yukle_technicianOwnOpenOrder_canEditItemsSeesOnlyActiveCatalogButCannotTakePayments()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Onarimda);

        await o.Presenter.YukleAsync();

        var k = o.Gorunum.Son.Eylemler.Kalem;
        Assert.True(k.Duzenlenebilir);
        Assert.False(k.KilitNedeniGerekli);
        Assert.False(k.OdemeEklenebilir);
        Assert.Equal(["Ekran", "Pil"], k.Parcalar.Select(p => p.Ad));
        Assert.Equal(["İşçilik"], k.Hizmetler.Select(h => h.Ad));
    }

    [Fact]
    public async Task Yukle_receptionist_cannotEditItemsButCanTakePayments_catalogNotLoaded()
    {
        var o = new Ortam(Resepsiyon, IsEmriDurumu.Onarimda);

        await o.Presenter.YukleAsync();

        var k = o.Gorunum.Son.Eylemler.Kalem;
        Assert.False(k.Duzenlenebilir);
        Assert.True(k.OdemeEklenebilir);
        Assert.Empty(k.Parcalar);
        Assert.Empty(k.Hizmetler);
        Assert.Empty(o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task Yukle_technicianOnClosedOwnOrder_cannotEditItems()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Iptal);

        await o.Presenter.YukleAsync();

        var k = o.Gorunum.Son.Eylemler.Kalem;
        Assert.False(k.Duzenlenebilir);
        Assert.False(k.KilitNedeniGerekli);
    }

    [Fact]
    public async Task Yukle_managerOnClosedOrder_editsWithReasonAndTakesPayments()
    {
        var o = new Ortam(Yonetici, IsEmriDurumu.TeslimEdildi);

        await o.Presenter.YukleAsync();

        var k = o.Gorunum.Son.Eylemler.Kalem;
        Assert.True(k.Duzenlenebilir);
        Assert.True(k.KilitNedeniGerekli);
        Assert.True(k.OdemeEklenebilir);
    }

    [Fact]
    public async Task Yukle_deliveredAfterRepair_showsWarrantyEnds()
    {
        var o = new Ortam(Resepsiyon, IsEmriDurumu.TeslimEdildi, parcaTutari: 800m);

        await o.Presenter.YukleAsync();

        var d = o.Gorunum.Son.Detay;
        Assert.True(d.GarantiGosterilir);
        Assert.Equal(d.TeslimTarihi!.Value.AddDays(90), d.Parcalar.Single().GarantiBitis);
    }

    [Fact]
    public async Task ParcaEkle_technician_addsRowDecrementsStockAndReloadsTotals()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Onarimda);
        await o.Presenter.YukleAsync();

        await o.Presenter.ParcaEkleAsync(1, 2);

        var satir = Assert.Single(o.Gorunum.Son.Detay.Parcalar);
        Assert.Equal(("Ekran", 2, 1000m, 2000m), (satir.Ad, satir.Adet, satir.BirimFiyat, satir.Tutar));
        Assert.Equal(2000m, o.Gorunum.Son.Detay.Toplam);
        Assert.Equal(3, o.Kayitlar.Stoklar[1]);
        Assert.Equal(1, o.Gorunum.Degisiklik);
    }

    [Fact]
    public async Task ParcaEkle_insufficientStock_hintsPartWaitingAndChangesNothing()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Onarimda);
        await o.Presenter.YukleAsync();

        await o.Presenter.ParcaEkleAsync(2, 1); // Pil: stok 0

        var hata = Assert.Single(o.Gorunum.Hatalar);
        Assert.Contains("Parça Bekliyor", hata);
        Assert.Empty(o.Parcalar);
        Assert.Equal(0, o.Gorunum.Degisiklik);
    }

    [Fact]
    public async Task ParcaKaldir_restoresStockAndRemovesRow()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Onarimda);
        await o.Presenter.YukleAsync();
        await o.Presenter.ParcaEkleAsync(1, 2);
        var id = o.Gorunum.Son.Detay.Parcalar.Single().Id;

        await o.Presenter.ParcaKaldirAsync(id);

        Assert.Empty(o.Gorunum.Son.Detay.Parcalar);
        Assert.Equal(5, o.Kayitlar.Stoklar[1]);
        Assert.Equal(2, o.Gorunum.Degisiklik);
    }

    [Fact]
    public async Task HizmetEkle_usesCatalogPriceWhenBlankAndEditedPriceWhenGiven()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Onarimda);
        await o.Presenter.YukleAsync();

        await o.Presenter.HizmetEkleAsync(1, null);
        await o.Presenter.HizmetEkleAsync(1, 450m);

        Assert.Equal([300m, 450m], o.Gorunum.Son.Detay.Hizmetler.Select(h => h.Ucret));
        Assert.Equal(750m, o.Gorunum.Son.Detay.Toplam);
    }

    [Fact]
    public async Task HizmetUcretiDegistirVeKaldir_updateRows()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Onarimda);
        await o.Presenter.YukleAsync();
        await o.Presenter.HizmetEkleAsync(1, null);
        var id = o.Gorunum.Son.Detay.Hizmetler.Single().Id;

        await o.Presenter.HizmetUcretiDegistirAsync(id, 275m);
        Assert.Equal(275m, o.Gorunum.Son.Detay.Hizmetler.Single().Ucret);

        await o.Presenter.HizmetKaldirAsync(id);
        Assert.Empty(o.Gorunum.Son.Detay.Hizmetler);
        Assert.Equal(3, o.Gorunum.Degisiklik);
    }

    [Fact]
    public async Task OdemeEkle_receptionist_updatesNetPaidAndBalance()
    {
        var o = new Ortam(Resepsiyon, IsEmriDurumu.Hazir, parcaTutari: 1000m);
        await o.Presenter.YukleAsync();

        await o.Presenter.OdemeEkleAsync(OdemeTuru.Kapora, OdemeYontemi.Nakit, 400m, "peşin");

        var d = o.Gorunum.Son.Detay;
        var odeme = Assert.Single(d.Odemeler);
        Assert.Equal((OdemeTuru.Kapora, 400m, "peşin"), (odeme.Tur, odeme.Tutar, odeme.Not));
        Assert.Equal((400m, 600m), (d.NetOdenen, d.Bakiye));
        Assert.Equal(1, o.Gorunum.Degisiklik);
    }

    [Fact]
    public async Task OdemeEkle_finalAboveBalance_showsRuleMessage()
    {
        var o = new Ortam(Resepsiyon, IsEmriDurumu.Hazir, parcaTutari: 1000m);
        await o.Presenter.YukleAsync();

        await o.Presenter.OdemeEkleAsync(OdemeTuru.Nihai, OdemeYontemi.Kart, 1500m, null);

        Assert.Equal(["Nihai ödeme bakiyeyi aşamaz (kalan bakiye: 1.000,00 ₺)."], o.Gorunum.Hatalar);
        Assert.Empty(o.Odemeler);
    }

    [Fact]
    public async Task OdemeEkle_technician_isRefusedBeforeReachingService()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Onarimda);
        await o.Presenter.YukleAsync();

        await o.Presenter.OdemeEkleAsync(OdemeTuru.Kapora, OdemeYontemi.Nakit, 100m, null);

        Assert.Equal(["Ödemeyi yalnızca Resepsiyon veya Yönetici alabilir."], o.Gorunum.Hatalar);
        Assert.Empty(o.Odemeler);
        Assert.Equal(0, o.Calistirici.CagriSayisi);
    }

    [Fact]
    public async Task KalemIslemi_receptionistAndTechnicianOnClosedOrder_areRefusedBeforeReachingService()
    {
        var resp = new Ortam(Resepsiyon, IsEmriDurumu.Onarimda);
        var tek = new Ortam(Teknisyen, IsEmriDurumu.Iptal);
        await resp.Presenter.YukleAsync();
        await tek.Presenter.YukleAsync();

        await resp.Presenter.ParcaEkleAsync(1, 1);
        await resp.Presenter.HizmetEkleAsync(1, null);
        await tek.Presenter.HizmetEkleAsync(1, null);

        Assert.All(resp.Gorunum.Hatalar, h => Assert.Equal("Bu iş emrinde parça ve hizmet kalemleri değiştirilemez.", h));
        Assert.Equal(2, resp.Gorunum.Hatalar.Count);
        Assert.Equal(["Bu iş emrinde parça ve hizmet kalemleri değiştirilemez."], tek.Gorunum.Hatalar);
        Assert.Equal(0, resp.Calistirici.CagriSayisi);
        Assert.Equal(0, tek.Calistirici.CagriSayisi);
    }

    [Fact]
    public async Task KalemIslemi_managerOnClosedOrder_needsReasonThenSucceeds()
    {
        var o = new Ortam(Yonetici, IsEmriDurumu.Iptal);
        await o.Presenter.YukleAsync();

        await o.Presenter.HizmetEkleAsync(1, null);
        Assert.Equal(["Kilitli iş emrini değiştirmek için neden girilmelidir."], o.Gorunum.Hatalar);
        Assert.Empty(o.Hizmetler);

        o.Gorunum.KalemKilitNedeni = "Unutulan işçilik eklendi";
        await o.Presenter.HizmetEkleAsync(1, null);
        Assert.Single(o.Hizmetler);
    }

    // ---------- AI önerisi ve kategori (A2) ----------

    [Fact]
    public async Task Yukle_aiPanel_listsCategoriesWithHoursAndPartTypesAndFlagsPassiveOnes()
    {
        var o = new Ortam(Yonetici);

        await o.Presenter.YukleAsync();

        var ai = o.Gorunum.Son.Eylemler.Ai;
        Assert.True(ai.AiEtkin);
        Assert.True(ai.Degistirilebilir);
        Assert.Equal([("Batarya", 1, true), ("Ekran", 3, true), ("Eski", 2, false)], ai.Kategoriler.Select(k => (k.Ad, k.TahminiSureSaat, k.Aktif)));
        Assert.Equal(["Cam", "LCD"], ai.Kategoriler.Single(k => k.Ad == "Ekran").ParcaTurleri);
        Assert.Equal((AiSonucDurumu.Cagrilmadi, null, null), (o.Gorunum.Son.Detay.AiDurum, o.Gorunum.Son.Detay.AiOnerilenKategoriId, o.Gorunum.Son.Detay.OnayliKategoriId));
    }

    [Theory]
    [InlineData(Rol.Yonetici, true)]
    [InlineData(Rol.Resepsiyon, true)]
    [InlineData(Rol.Teknisyen, true)]
    public async Task Yukle_aiPanel_isChangeableForEveryRoleOnAnOpenOwnedOrder(Rol rol, bool beklenen)
    {
        var oturum = rol switch { Rol.Yonetici => Yonetici, Rol.Resepsiyon => Resepsiyon, _ => Teknisyen };
        var o = new Ortam(oturum, IsEmriDurumu.Onarimda);

        await o.Presenter.YukleAsync();

        Assert.Equal(beklenen, o.Gorunum.Son.Eylemler.Ai.Degistirilebilir);
    }

    [Fact]
    public async Task Yukle_aiPanel_deliveredOrderIsReadOnly()
    {
        var o = new Ortam(Yonetici, IsEmriDurumu.TeslimEdildi);

        await o.Presenter.YukleAsync();

        Assert.False(o.Gorunum.Son.Eylemler.Ai.Degistirilebilir);
    }

    [Fact]
    public async Task Yukle_aiProviderNotConfigured_panelReportsDisabled()
    {
        var o = new Ortam(Yonetici);
        o.Ai.Etkin = false;

        await o.Presenter.YukleAsync();

        Assert.False(o.Gorunum.Son.Eylemler.Ai.AiEtkin);
    }

    [Fact]
    public async Task AiOneriAl_suggestsCategoryAndKeepsTheFirstSuggestionOnTheOrder()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Onarimda);
        await o.Presenter.YukleAsync();

        await o.Presenter.AiOneriAlAsync();

        var d = o.Gorunum.Son.Detay;
        Assert.Equal((AiSonucDurumu.Onerildi, 1, null), (d.AiDurum, d.AiOnerilenKategoriId, d.OnayliKategoriId));
        Assert.Equal(1, o.Ai.CagriSayisi);
        Assert.Empty(o.Gorunum.Hatalar);
        Assert.Equal(1, o.Gorunum.Degisiklik);
    }

    [Fact]
    public async Task AiOneriAl_modelNotSure_recordsNotSureWithoutCategory()
    {
        var o = new Ortam(Resepsiyon);
        o.Ai.Cevap = """{"kategori":"EMIN_DEGIL"}""";
        await o.Presenter.YukleAsync();

        await o.Presenter.AiOneriAlAsync();

        var d = o.Gorunum.Son.Detay;
        Assert.Equal((AiSonucDurumu.EminDegil, null), (d.AiDurum, d.AiOnerilenKategoriId));
        Assert.Empty(o.Gorunum.Hatalar);
    }

    [Fact]
    public async Task AiOneriAl_providerFails_showsPlainMessageAndRecordsClosedState()
    {
        var o = new Ortam(Resepsiyon);
        o.Ai.Hata = true;
        await o.Presenter.YukleAsync();

        await o.Presenter.AiOneriAlAsync();

        Assert.Equal([ArizaSiniflandirmaServisi.KapaliMesaji], o.Gorunum.Hatalar);
        Assert.Equal(AiSonucDurumu.Kapali, o.Gorunum.Son.Detay.AiDurum);
    }

    [Fact]
    public async Task AiOneriAl_invalidModelAnswer_showsPlainMessageAndNoCategory()
    {
        var o = new Ortam(Resepsiyon);
        o.Ai.Cevap = """{"kategori":"Uydurma"}""";
        await o.Presenter.YukleAsync();

        await o.Presenter.AiOneriAlAsync();

        Assert.Equal([ArizaSiniflandirmaServisi.GecersizMesaji], o.Gorunum.Hatalar);
        Assert.Null(o.Gorunum.Son.Detay.AiOnerilenKategoriId);
    }

    [Fact]
    public async Task AiOneriAl_aiDisabled_isRefusedWithoutCallingProviderOrWritingAnything()
    {
        var o = new Ortam(Resepsiyon);
        o.Ai.Etkin = false;
        await o.Presenter.YukleAsync();

        await o.Presenter.AiOneriAlAsync();

        Assert.Equal([ArizaSiniflandirmaServisi.KapaliMesaji], o.Gorunum.Hatalar);
        Assert.Equal(0, o.Ai.CagriSayisi);
        Assert.Equal(0, o.Calistirici.CagriSayisi);
        Assert.Equal(AiSonucDurumu.Cagrilmadi, o.IsEmri.AiSonucDurumu);
    }

    [Fact]
    public async Task AiOneriAl_onDeliveredOrder_isRefusedBeforeReachingService()
    {
        var o = new Ortam(Yonetici, IsEmriDurumu.TeslimEdildi);
        await o.Presenter.YukleAsync();

        await o.Presenter.AiOneriAlAsync();

        Assert.Equal(["Bu iş emri için AI önerisi alınamaz."], o.Gorunum.Hatalar);
        Assert.Equal(0, o.Ai.CagriSayisi);
        Assert.Equal(0, o.Calistirici.CagriSayisi);
    }

    [Fact]
    public async Task AiOneriAl_afterDefiniteResult_doesNotCallProviderAgain()
    {
        var o = new Ortam(Resepsiyon);
        await o.Presenter.YukleAsync();
        await o.Presenter.AiOneriAlAsync();

        await o.Presenter.AiOneriAlAsync();

        Assert.Equal(1, o.Ai.CagriSayisi);
    }

    [Fact]
    public async Task KategoriOnayla_savesApprovedCategoryAndLeavesTheSuggestionUntouched()
    {
        var o = new Ortam(Teknisyen, IsEmriDurumu.Onarimda);
        await o.Presenter.YukleAsync();
        await o.Presenter.AiOneriAlAsync(); // öneri: Ekran (1)

        await o.Presenter.KategoriOnaylaAsync(2); // kullanıcı Batarya'ya düzeltir

        var d = o.Gorunum.Son.Detay;
        Assert.Equal((1, 2), (d.AiOnerilenKategoriId, d.OnayliKategoriId));
        Assert.Empty(o.Gorunum.Hatalar);
        Assert.Equal(2, o.Gorunum.Degisiklik);
    }

    [Fact]
    public async Task KategoriOnayla_worksWithoutAnyAiSuggestion()
    {
        var o = new Ortam(Resepsiyon);
        o.Ai.Etkin = false;
        await o.Presenter.YukleAsync();

        await o.Presenter.KategoriOnaylaAsync(1);

        Assert.Equal(1, o.Gorunum.Son.Detay.OnayliKategoriId);
    }

    [Fact]
    public async Task KategoriOnayla_passiveCategory_showsServiceMessage()
    {
        var o = new Ortam(Resepsiyon);
        await o.Presenter.YukleAsync();

        await o.Presenter.KategoriOnaylaAsync(3);

        Assert.Equal(["Seçilen arıza kategorisi bulunamadı ya da pasif."], o.Gorunum.Hatalar);
        Assert.Null(o.IsEmri.OnayliKategoriId);
    }

    [Fact]
    public async Task KategoriOnayla_onDeliveredOrder_isRefusedBeforeReachingService()
    {
        var o = new Ortam(Yonetici, IsEmriDurumu.TeslimEdildi);
        await o.Presenter.YukleAsync();

        await o.Presenter.KategoriOnaylaAsync(1);

        Assert.Equal(["Bu iş emri için kategori onaylanamaz."], o.Gorunum.Hatalar);
        Assert.Equal(0, o.Calistirici.CagriSayisi);
    }

    [Fact]
    public async Task AiKomutlari_beforeLoad_askToReopen()
    {
        var o = new Ortam(Resepsiyon);

        await o.Presenter.AiOneriAlAsync();
        await o.Presenter.KategoriOnaylaAsync(1);

        Assert.Equal(2, o.Gorunum.Hatalar.Count);
        Assert.All(o.Gorunum.Hatalar, h => Assert.StartsWith("İş emri yüklenemedi", h));
        Assert.Equal(0, o.Calistirici.CagriSayisi);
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
