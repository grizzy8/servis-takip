using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Sunum;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Tests.Application.Sunum;

public class IsEmriListePresenterTests
{
    private static readonly Oturum Resepsiyon = new(5, "resp", "Recep Siyon", Rol.Resepsiyon);
    private static readonly Oturum Yonetici = new(1, "admin", "Admin", Rol.Yonetici);
    private static readonly Oturum Teknisyen = new(7, "tek", "Tek Nisyen", Rol.Teknisyen);

    private static readonly DurumSecenegi TumDurumlar = new("Tüm durumlar", null);
    private static readonly TeknisyenSecenegi TumTeknisyenler = new("Tüm teknisyenler", null, false);

    private sealed class SahteGorunum : IIsEmriListeGorunumu
    {
        public IsEmriFiltreSecimi Filtre { get; set; } = new(TumDurumlar, TumTeknisyenler, null, null, null);
        public Func<int?>? KabulIslemi { get; set; }
        public Func<int, bool>? DetayIslemi { get; set; }
        public List<int> AcilanDetaylar { get; } = [];

        public List<bool> MesgulDegerleri { get; } = [];
        public List<(IReadOnlyList<IsEmriListeSatiri> Satirlar, SayfaBilgisi Sayfa, int? SeciliId)> Listeler { get; } = [];
        public List<string> Hatalar { get; } = [];
        public List<(IReadOnlyList<DurumSecenegi> Durumlar, IReadOnlyList<TeknisyenSecenegi>? Teknisyenler, bool YeniGorunur)> Kurulumlar { get; } = [];
        public int KabulAcilisi { get; private set; }
        public int Sifirlama { get; private set; }
        public List<string?> BosNotlari { get; } = [];

        public bool Mesgul { set => MesgulDegerleri.Add(value); }

        public (IReadOnlyList<IsEmriListeSatiri> Satirlar, SayfaBilgisi Sayfa, int? SeciliId) Son => Listeler[^1];

        public void ArayuzuKur(IReadOnlyList<DurumSecenegi> durumlar, IReadOnlyList<TeknisyenSecenegi>? teknisyenler, bool yeniIsEmriGorunur) =>
            Kurulumlar.Add((durumlar, teknisyenler, yeniIsEmriGorunur));

        public void BosSonucNotuAyarla(string? not) => BosNotlari.Add(not);

        public void SatirlariGoster(IReadOnlyList<IsEmriListeSatiri> satirlar, SayfaBilgisi sayfa, int? seciliId) =>
            Listeler.Add((satirlar, sayfa, seciliId));

        public void FiltreleriSifirla()
        {
            Sifirlama++;
            Filtre = new IsEmriFiltreSecimi(TumDurumlar, TumTeknisyenler, null, null, null);
        }

        public void HataGoster(string mesaj) => Hatalar.Add(mesaj);

        public bool DetayFormunuAc(int isEmriId)
        {
            AcilanDetaylar.Add(isEmriId);
            return DetayIslemi?.Invoke(isEmriId) ?? false;
        }

        public int? KabulFormunuAc()
        {
            KabulAcilisi++;
            return KabulIslemi?.Invoke();
        }
    }

    private sealed class Ortam
    {
        public SahteGorunum Gorunum { get; } = new();
        public SahteIsEmriSorguDeposu Depo { get; } = new();
        public SahteKullaniciYonetimDeposu Kullanicilar { get; } = new();
        public List<Exception> Gunluk { get; } = [];
        public IsEmriListePresenter Presenter { get; }

        public Ortam(Oturum? oturum = null)
        {
            Kullanicilar.Tohumla("ayse", Rol.Teknisyen);
            Kullanicilar.Tohumla("pasif", Rol.Teknisyen, aktif: false);
            Kullanicilar.Tohumla("recep", Rol.Resepsiyon);
            var yonetim = new KullaniciYonetimServisi(Kullanicilar, new SahteAcikIsEmriSorgusu(), new SahteOzetleyici());
            Presenter = new IsEmriListePresenter(
                Gorunum, new IsEmriSorguServisi(Depo), yonetim, oturum ?? Resepsiyon, Gunluk.Add);
        }
    }

    [Fact]
    public async Task Yukle_receptionist_buildsFiltersWithActiveTechniciansAndShowsNewButton()
    {
        var o = new Ortam();

        await o.Presenter.YukleAsync();

        var (durumlar, teknisyenler, yeniGorunur) = Assert.Single(o.Gorunum.Kurulumlar);
        Assert.True(yeniGorunur);
        Assert.Equal(9, durumlar.Count); // çoklu seçim kutusunda her durum ayrı madde
        Assert.All(durumlar, d => Assert.Single(d.Durumlar!));
        Assert.Equal(9, durumlar.SelectMany(d => d.Durumlar!).Distinct().Count());
        Assert.Equal(["Tüm teknisyenler", "Atanmamış", "ayse"], teknisyenler!.Select(t => t.Baslik));
        Assert.True(teknisyenler![1].SadeceAtanmamis);
    }

    [Fact]
    public async Task Yukle_technician_hidesTechnicianFilterAndNewButtonAndScopesQueryToSelf()
    {
        var o = new Ortam(Teknisyen);
        o.Depo.SatirEkle(1, "2026-000001", teknisyenId: 7, teknisyenAd: "Tek");
        o.Depo.SatirEkle(1, "2026-000002", teknisyenId: 9, teknisyenAd: "Başka");

        await o.Presenter.YukleAsync();

        var (_, teknisyenler, yeniGorunur) = Assert.Single(o.Gorunum.Kurulumlar);
        Assert.Null(teknisyenler);
        Assert.False(yeniGorunur);
        Assert.Equal(7, o.Depo.SonSorgu!.TeknisyenId);
        Assert.Equal(["2026-000001"], o.Gorunum.Son.Satirlar.Select(s => s.IsEmriNo));
    }

    [Fact]
    public async Task Filtre_technicianTamperedView_stillScopedToOwnWorkOrders()
    {
        var o = new Ortam(Teknisyen);
        await o.Presenter.YukleAsync();
        o.Gorunum.Filtre = o.Gorunum.Filtre with { Teknisyen = new TeknisyenSecenegi("x", 9, false) };

        await o.Presenter.FiltreDegistiAsync();

        Assert.Equal(7, o.Depo.SonSorgu!.TeknisyenId);
        Assert.False(o.Depo.SonSorgu.SadeceAtanmamis);
    }

    [Fact]
    public async Task Yukle_showsFirstPageNewestFirstWithPageInfo()
    {
        var o = new Ortam();
        for (var i = 1; i <= 120; i++) { o.Depo.SatirEkle(1, $"2026-{i:D6}"); }

        await o.Presenter.YukleAsync();

        var (satirlar, sayfa, secili) = o.Gorunum.Son;
        Assert.Equal(50, satirlar.Count);
        Assert.Equal("2026-000120", satirlar[0].IsEmriNo);
        Assert.Equal(new SayfaBilgisi(1, 3, 120), sayfa);
        Assert.False(sayfa.OncekiVar);
        Assert.True(sayfa.SonrakiVar);
        Assert.Null(secili);
    }

    [Fact]
    public async Task Sayfalama_nextAndPrevious_moveAndStopAtEdges()
    {
        var o = new Ortam();
        for (var i = 1; i <= 120; i++) { o.Depo.SatirEkle(1, $"2026-{i:D6}"); }
        await o.Presenter.YukleAsync();

        await o.Presenter.OncekiSayfaAsync();
        Assert.Equal(1, o.Gorunum.Son.Sayfa.Sayfa); // ilk sayfada geri gitmez

        await o.Presenter.SonrakiSayfaAsync();
        await o.Presenter.SonrakiSayfaAsync();
        Assert.Equal(3, o.Gorunum.Son.Sayfa.Sayfa);
        Assert.Equal(20, o.Gorunum.Son.Satirlar.Count);

        var sorguSayisi = o.Depo.SorguSayisi;
        await o.Presenter.SonrakiSayfaAsync();
        Assert.Equal(3, o.Gorunum.Son.Sayfa.Sayfa);
        Assert.Equal(sorguSayisi, o.Depo.SorguSayisi); // son sayfada gereksiz sorgu yok

        await o.Presenter.OncekiSayfaAsync();
        Assert.Equal(2, o.Gorunum.Son.Sayfa.Sayfa);
    }

    [Fact]
    public async Task FiltreDegisti_resetsToFirstPage()
    {
        var o = new Ortam();
        for (var i = 1; i <= 120; i++) { o.Depo.SatirEkle(1, $"2026-{i:D6}"); }
        await o.Presenter.YukleAsync();
        await o.Presenter.SonrakiSayfaAsync();

        await o.Presenter.FiltreDegistiAsync();

        Assert.Equal(1, o.Gorunum.Son.Sayfa.Sayfa);
        Assert.Equal(0, o.Depo.SonSorgu!.Atla);
    }

    [Fact]
    public async Task FiltreDegisti_passesStatusTechnicianDatesAndSearchToQuery()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        var durum = new DurumSecenegi("Onarımda", [IsEmriDurumu.Onarimda]);
        o.Gorunum.Filtre = new IsEmriFiltreSecimi(
            durum, new TeknisyenSecenegi("ayse", 2, false), new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 15), "iphone");

        await o.Presenter.FiltreDegistiAsync();

        var s = o.Depo.SonSorgu!;
        Assert.Equal([IsEmriDurumu.Onarimda], s.Durumlar);
        Assert.Equal(2, s.TeknisyenId);
        Assert.NotNull(s.AcilisBaslangicUtc);
        Assert.NotNull(s.AcilisBitisUtcHaric);
        Assert.NotNull(s.Arama);
    }

    [Fact]
    public async Task FiltreDegisti_multipleStatuses_passesAllOfThemToQuery()
    {
        var o = new Ortam();
        o.Depo.SatirEkle(1, "2026-000001", IsEmriDurumu.Hazir);
        o.Depo.SatirEkle(1, "2026-000002", IsEmriDurumu.Onarimda);
        o.Depo.SatirEkle(1, "2026-000003", IsEmriDurumu.Beklemede);
        await o.Presenter.YukleAsync();
        o.Gorunum.Filtre = o.Gorunum.Filtre with
        {
            Durum = new DurumSecenegi("Hazır, Onarımda", [IsEmriDurumu.Hazir, IsEmriDurumu.Onarimda]),
        };

        await o.Presenter.FiltreDegistiAsync();

        Assert.Equal([IsEmriDurumu.Hazir, IsEmriDurumu.Onarimda], o.Depo.SonSorgu!.Durumlar);
        Assert.Equal(["2026-000002", "2026-000001"], o.Gorunum.Son.Satirlar.Select(s => s.IsEmriNo).Order(StringComparer.Ordinal).Reverse());
    }

    [Fact]
    public async Task FiltreDegisti_emptyResultWithActiveFilters_explainsWhichFiltersAreActive()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        o.Gorunum.Filtre = o.Gorunum.Filtre with
        {
            Teknisyen = new TeknisyenSecenegi("ayse", 2, false),
            Arama = "000016",
        };

        await o.Presenter.FiltreDegistiAsync();

        var not = o.Gorunum.BosNotlari[^1];
        Assert.NotNull(not);
        Assert.Contains("Teknisyen = ayse", not);
        Assert.Contains("Arama = \"000016\"", not);
        Assert.Contains("Süzgeçleri temizle", not);
    }

    [Fact]
    public async Task Yukle_emptyResultWithoutFilters_hasNoFilterNote()
    {
        var o = new Ortam();

        await o.Presenter.YukleAsync();

        Assert.Null(o.Gorunum.BosNotlari[^1]);
    }

    [Fact]
    public async Task FiltreDegisti_rowsFound_clearsTheNote()
    {
        var o = new Ortam();
        o.Depo.SatirEkle(1, "2026-000001");
        await o.Presenter.YukleAsync();
        o.Gorunum.Filtre = o.Gorunum.Filtre with { Arama = "yok-boyle-bir-sey" };
        await o.Presenter.FiltreDegistiAsync();
        o.Gorunum.Filtre = o.Gorunum.Filtre with { Arama = null };

        await o.Presenter.FiltreDegistiAsync();

        Assert.Null(o.Gorunum.BosNotlari[^1]);
    }

    [Fact]
    public async Task FiltreDegisti_unassignedChoice_filtersUnassigned()
    {
        var o = new Ortam();
        o.Depo.SatirEkle(1, "2026-000001", teknisyenId: 2, teknisyenAd: "Ayşe");
        o.Depo.SatirEkle(1, "2026-000002");
        await o.Presenter.YukleAsync();
        o.Gorunum.Filtre = o.Gorunum.Filtre with { Teknisyen = new TeknisyenSecenegi("Atanmamış", null, true) };

        await o.Presenter.FiltreDegistiAsync();

        Assert.Equal(["2026-000002"], o.Gorunum.Son.Satirlar.Select(s => s.IsEmriNo));
    }

    [Fact]
    public async Task FiltreDegisti_invalidDateRange_showsRuleMessageAndKeepsList()
    {
        var o = new Ortam();
        o.Depo.SatirEkle(1, "2026-000001");
        await o.Presenter.YukleAsync();
        var onceki = o.Gorunum.Listeler.Count;
        o.Gorunum.Filtre = o.Gorunum.Filtre with { Baslangic = new DateOnly(2026, 12, 20), Bitis = new DateOnly(2026, 12, 1) };

        await o.Presenter.FiltreDegistiAsync();

        Assert.Equal(["Başlangıç tarihi bitiş tarihinden sonra olamaz."], o.Gorunum.Hatalar);
        Assert.Equal(onceki, o.Gorunum.Listeler.Count);
        Assert.Empty(o.Gunluk); // beklenen kural hatası günlüğü doldurmaz
    }

    [Fact]
    public async Task Listele_unexpectedFailure_showsGenericMessageAndLogs()
    {
        var o = new Ortam();
        o.Depo.Oncesi = _ => throw new InvalidOperationException("Host=gizli;Password=abc");

        await o.Presenter.YukleAsync();

        var mesaj = Assert.Single(o.Gorunum.Hatalar);
        Assert.DoesNotContain("Password", mesaj);
        Assert.Single(o.Gunluk);
    }

    [Fact]
    public async Task FiltreDegisti_lastRequestWins_slowOlderResultIsDiscarded()
    {
        var o = new Ortam();
        o.Depo.SatirEkle(1, "2026-000001", IsEmriDurumu.Beklemede);
        o.Depo.SatirEkle(1, "2026-000002", IsEmriDurumu.Hazir);
        await o.Presenter.YukleAsync();
        var onceki = o.Gorunum.Listeler.Count;

        var yavas = new TaskCompletionSource();
        var cagri = 0;
        o.Depo.Oncesi = async _ =>
        {
            if (Interlocked.Increment(ref cagri) == 1) { await yavas.Task; }
        };

        o.Gorunum.Filtre = o.Gorunum.Filtre with { Durum = new DurumSecenegi("Beklemede", [IsEmriDurumu.Beklemede]) };
        var eski = o.Presenter.FiltreDegistiAsync();
        o.Gorunum.Filtre = o.Gorunum.Filtre with { Durum = new DurumSecenegi("Hazır", [IsEmriDurumu.Hazir]) };
        await o.Presenter.FiltreDegistiAsync();
        yavas.SetResult();
        await eski;

        Assert.Equal(onceki + 1, o.Gorunum.Listeler.Count);
        Assert.Equal(["2026-000002"], o.Gorunum.Son.Satirlar.Select(s => s.IsEmriNo));
    }

    [Fact]
    public async Task YeniIsEmri_created_resetsFiltersReloadsFirstPageAndSelectsNewRow()
    {
        var o = new Ortam();
        var yeni = o.Depo.SatirEkle(1, "2026-000001");
        await o.Presenter.YukleAsync();
        o.Gorunum.Filtre = o.Gorunum.Filtre with { Arama = "bulunmaz" };
        o.Gorunum.KabulIslemi = () => yeni.Id;

        await o.Presenter.YeniIsEmriAsync();

        Assert.Equal(1, o.Gorunum.Sifirlama);
        Assert.Equal(yeni.Id, o.Gorunum.Son.SeciliId);
        Assert.Equal(1, o.Gorunum.Son.Sayfa.Sayfa);
        Assert.Equal([true, false], o.Gorunum.MesgulDegerleri);
    }

    [Fact]
    public async Task YeniIsEmri_cancelled_doesNotReload()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        var sorgu = o.Depo.SorguSayisi;
        o.Gorunum.KabulIslemi = () => null;

        await o.Presenter.YeniIsEmriAsync();

        Assert.Equal(1, o.Gorunum.KabulAcilisi);
        Assert.Equal(sorgu, o.Depo.SorguSayisi);
        Assert.Equal(0, o.Gorunum.Sifirlama);
    }

    [Fact]
    public async Task YeniIsEmri_technician_neverOpensForm()
    {
        var o = new Ortam(Teknisyen);
        await o.Presenter.YukleAsync();

        await o.Presenter.YeniIsEmriAsync();

        Assert.Equal(0, o.Gorunum.KabulAcilisi);
    }

    [Fact]
    public async Task YeniIsEmri_doubleClick_secondCallIgnoredWhileFormOpen()
    {
        var o = new Ortam(Yonetici);
        await o.Presenter.YukleAsync();
        Task? ikinci = null;
        o.Gorunum.KabulIslemi = () =>
        {
            o.Gorunum.KabulIslemi = () => null; // yeniden girişte sonsuz özyineleme olmasın
            ikinci = o.Presenter.YeniIsEmriAsync(); // form açıkken ikinci tıklama
            return null;
        };

        await o.Presenter.YeniIsEmriAsync();
        await ikinci!;

        Assert.Equal(1, o.Gorunum.KabulAcilisi);
    }

    [Fact]
    public async Task DetayAc_changed_reloadsCurrentPageKeepingSelectionAndFilters()
    {
        var o = new Ortam();
        for (var i = 1; i <= 60; i++) { o.Depo.SatirEkle(1, $"2026-{i:D6}"); }
        await o.Presenter.YukleAsync();
        await o.Presenter.SonrakiSayfaAsync();
        var secili = o.Gorunum.Son.Satirlar[0].Id;
        o.Gorunum.DetayIslemi = _ => true;
        var sorgu = o.Depo.SorguSayisi;

        await o.Presenter.DetayAcAsync(secili);

        Assert.Equal([secili], o.Gorunum.AcilanDetaylar);
        Assert.Equal(sorgu + 1, o.Depo.SorguSayisi);
        Assert.Equal(2, o.Gorunum.Son.Sayfa.Sayfa);
        Assert.Equal(secili, o.Gorunum.Son.SeciliId);
        Assert.Equal(0, o.Gorunum.Sifirlama);
        Assert.Equal([true, false], o.Gorunum.MesgulDegerleri);
    }

    [Fact]
    public async Task DetayAc_unchanged_doesNotReload()
    {
        var o = new Ortam();
        var satir = o.Depo.SatirEkle(1, "2026-000001");
        await o.Presenter.YukleAsync();
        var sorgu = o.Depo.SorguSayisi;
        o.Gorunum.DetayIslemi = _ => false;

        await o.Presenter.DetayAcAsync(satir.Id);

        Assert.Single(o.Gorunum.AcilanDetaylar);
        Assert.Equal(sorgu, o.Depo.SorguSayisi);
    }

    [Theory]
    [InlineData(Rol.Teknisyen)]
    [InlineData(Rol.Resepsiyon)]
    [InlineData(Rol.Yonetici)]
    public async Task DetayAc_everyRoleMayOpenDetail(Rol rol)
    {
        var o = new Ortam(new Oturum(7, "x", "X", rol));
        var satir = o.Depo.SatirEkle(1, "2026-000001", teknisyenId: 7, teknisyenAd: "X");
        await o.Presenter.YukleAsync();

        await o.Presenter.DetayAcAsync(satir.Id);

        Assert.Equal([satir.Id], o.Gorunum.AcilanDetaylar);
    }

    [Fact]
    public async Task DetayAc_doubleClick_secondCallIgnoredWhileFormOpen()
    {
        var o = new Ortam(Yonetici);
        var satir = o.Depo.SatirEkle(1, "2026-000001");
        await o.Presenter.YukleAsync();
        Task? ikinci = null;
        o.Gorunum.DetayIslemi = id =>
        {
            o.Gorunum.DetayIslemi = _ => false; // yeniden girişte sonsuz özyineleme olmasın
            ikinci = o.Presenter.DetayAcAsync(id);
            return false;
        };

        await o.Presenter.DetayAcAsync(satir.Id);
        await ikinci!;

        Assert.Single(o.Gorunum.AcilanDetaylar);
    }

    [Fact]
    public async Task Yenile_keepsCurrentPageAndFilters()
    {
        var o = new Ortam();
        for (var i = 1; i <= 60; i++) { o.Depo.SatirEkle(1, $"2026-{i:D6}"); }
        await o.Presenter.YukleAsync();
        await o.Presenter.SonrakiSayfaAsync();

        await o.Presenter.YenileAsync();

        Assert.Equal(2, o.Gorunum.Son.Sayfa.Sayfa);
        Assert.Equal(50, o.Depo.SonSorgu!.Atla);
    }

    [Fact]
    public async Task FiltreleriTemizle_resetsViewAndReloads()
    {
        var o = new Ortam();
        await o.Presenter.YukleAsync();
        var sorgu = o.Depo.SorguSayisi;

        await o.Presenter.FiltreleriTemizleAsync();

        Assert.Equal(1, o.Gorunum.Sifirlama);
        Assert.Equal(sorgu + 1, o.Depo.SorguSayisi);
    }

    [Fact]
    public async Task Yenile_pageBecameEmpty_fallsBackToLastPage()
    {
        var o = new Ortam();
        for (var i = 1; i <= 60; i++) { o.Depo.SatirEkle(1, $"2026-{i:D6}"); }
        await o.Presenter.YukleAsync();
        await o.Presenter.SonrakiSayfaAsync();
        o.Depo.Satirlar.RemoveRange(0, 15); // 45 kayıt kaldı: 2. sayfa artık boş

        await o.Presenter.YenileAsync();

        Assert.Equal(new SayfaBilgisi(1, 1, 45), o.Gorunum.Son.Sayfa);
        Assert.Equal(45, o.Gorunum.Son.Satirlar.Count);
    }

    [Fact]
    public async Task Filtre_technicianPicksUnassigned_ignoredAndStillScopedToSelf()
    {
        var o = new Ortam(Teknisyen);
        await o.Presenter.YukleAsync();
        o.Gorunum.Filtre = o.Gorunum.Filtre with { Teknisyen = new TeknisyenSecenegi("Atanmamış", null, true) };

        await o.Presenter.FiltreDegistiAsync();

        Assert.Empty(o.Gorunum.Hatalar); // "teknisyen + atanmamış" kural hatasına düşmemeli
        Assert.Equal(7, o.Depo.SonSorgu!.TeknisyenId);
        Assert.False(o.Depo.SonSorgu.SadeceAtanmamis);
    }
}
