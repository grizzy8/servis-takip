using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Raporlar;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Tests.Application.Sunum;

/// <summary>Raporlar sayfası: üç tabloyu yükleme, önizleme, hata yolu.</summary>
public class RaporSayfasiPresenterTests
{
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);
    private static readonly Oturum Resepsiyon = new(2, "recep", "R", Rol.Resepsiyon);

    private sealed class SahteDepo : IRaporDeposu
    {
        public Func<Task>? OdemeSirasinda { get; set; }

        public Task<IReadOnlyList<OdemeKaydi>> OdemeleriGetirAsync(DateTime b, DateTime e, CancellationToken ct = default)
        {
            var sonuc = OdemeSirasinda?.Invoke() ?? Task.CompletedTask;
            return sonuc.ContinueWith<IReadOnlyList<OdemeKaydi>>(_ =>
                [new OdemeKaydi(new DateTime(2026, 12, 5, 9, 0, 0, DateTimeKind.Utc), OdemeTuru.Nihai, 750m)], ct);
        }

        public Task<IReadOnlyList<DurumAdedi>> AcikIsEmriSayilariAsync(DateTime b, DateTime e, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<DurumAdedi>>([new DurumAdedi(IsEmriDurumu.Onarimda, 2)]);

        public Task<IReadOnlyList<ParcaKullanimi>> ParcaKullanimlariAsync(DateTime b, DateTime e, int ilk, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<ParcaKullanimi>>([new ParcaKullanimi(1, "Ekran", 3, 2)]);
    }

    private sealed class SahteGorunum : IRaporSayfasiGorunumu
    {
        public DateOnly Baslangic { get; set; } = new(2026, 12, 1);
        public DateOnly Bitis { get; set; } = new(2026, 12, 31);
        public List<bool> MesgulDegerleri { get; } = [];
        public List<string> Hatalar { get; } = [];
        public Dictionary<RaporTuru, List<RaporTablosu>> Tablolar { get; } = [];
        public List<RaporTablosu> Onizlemeler { get; } = [];
        public bool Mesgul { set => MesgulDegerleri.Add(value); }
        public void HataGoster(string mesaj) => Hatalar.Add(mesaj);

        public void TabloGoster(RaporTuru tur, RaporTablosu tablo)
        {
            if (!Tablolar.TryGetValue(tur, out var liste))
            {
                Tablolar[tur] = liste = [];
            }

            liste.Add(tablo);
        }

        public void OnizlemeAc(RaporTablosu tablo) => Onizlemeler.Add(tablo);
    }

    private static (RaporSayfasiPresenter P, SahteGorunum G, SahteDepo D) Kur(Oturum? oturum = null)
    {
        var gorunum = new SahteGorunum();
        var depo = new SahteDepo();
        return (new RaporSayfasiPresenter(gorunum, new RaporServisi(depo), oturum ?? Yonetici), gorunum, depo);
    }

    [Fact]
    public void VarsayilanAralik_isTurkishCurrentMonthStartToToday()
    {
        // 31 Aralık 22:30 UTC = 1 Ocak 01:30 Türkiye → ay Ocak'tır.
        var (bas, bit) = RaporSayfasiPresenter.VarsayilanAralik(new DateTime(2026, 12, 31, 22, 30, 0, DateTimeKind.Utc));

        Assert.Equal((new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 1)), (bas, bit));
    }

    [Fact]
    public async Task Yukle_showsAllThreeReportsForTheSelectedRange()
    {
        var (p, g, _) = Kur();

        await p.YukleAsync();

        Assert.Equal("750,00 ₺", g.Tablolar[RaporTuru.AylikGelir].Single().Satirlar[0][3]);
        Assert.Equal(["Onarımda", "2"], g.Tablolar[RaporTuru.AcikIsEmirleri].Single().Satirlar[0]);
        Assert.Equal("Ekran", g.Tablolar[RaporTuru.ParcaKullanimi].Single().Satirlar[0][1]);
        Assert.Equal("01.12.2026 – 31.12.2026", g.Tablolar[RaporTuru.AylikGelir].Single().AraBaslik);
        Assert.Empty(g.Hatalar);
    }

    [Fact]
    public async Task Yukle_invalidRange_showsServiceMessage_andShowsNoTables()
    {
        var (p, g, _) = Kur();
        g.Baslangic = new DateOnly(2026, 12, 20);
        g.Bitis = new DateOnly(2026, 12, 10);

        await p.YukleAsync();

        Assert.Equal(["Başlangıç tarihi bitiş tarihinden sonra olamaz."], g.Hatalar);
        Assert.Empty(g.Tablolar);
    }

    [Fact]
    public async Task Yukle_nonManager_showsRoleMessage()
    {
        var (p, g, _) = Kur(Resepsiyon);

        await p.YukleAsync();

        Assert.Equal(["Rapor görüntüleme yalnızca Yönetici tarafından yapılır."], g.Hatalar);
        Assert.Empty(g.Tablolar);
    }

    [Fact]
    public async Task Yukle_lastRequestWins_whenAnEarlierLoadFinishesLater()
    {
        var (p, g, d) = Kur();
        var birinciBekler = new TaskCompletionSource();
        var ilk = true;
        d.OdemeSirasinda = () =>
        {
            if (ilk)
            {
                ilk = false;
                return birinciBekler.Task;
            }

            return Task.CompletedTask;
        };

        var birinci = p.YukleAsync();
        g.Baslangic = new DateOnly(2026, 11, 1);
        var ikinci = p.YukleAsync();
        await ikinci;
        birinciBekler.SetResult();
        await birinci;

        Assert.Single(g.Tablolar[RaporTuru.AylikGelir]);
        Assert.Equal("01.11.2026 – 31.12.2026", g.Tablolar[RaporTuru.AylikGelir].Single().AraBaslik);
    }

    [Theory]
    [InlineData(RaporTuru.AylikGelir, "Aylık Gelir")]
    [InlineData(RaporTuru.AcikIsEmirleri, "Açık İş Emirleri")]
    [InlineData(RaporTuru.ParcaKullanimi, "En Çok Kullanılan Parçalar")]
    public async Task Onizle_sendsTheChosenReportToPreview(RaporTuru tur, string baslik)
    {
        var (p, g, _) = Kur();

        await p.OnizleAsync(tur);

        Assert.Equal(baslik, g.Onizlemeler.Single().Baslik);
        Assert.Equal([true, false], g.MesgulDegerleri);
    }

    [Fact]
    public async Task Onizle_failure_showsMessage_andOpensNoPreview()
    {
        var (p, g, _) = Kur(Resepsiyon);

        await p.OnizleAsync(RaporTuru.AylikGelir);

        Assert.Single(g.Hatalar);
        Assert.Empty(g.Onizlemeler);
        Assert.Equal([true, false], g.MesgulDegerleri);
    }
}
