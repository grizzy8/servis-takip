using ServisTakip.Application.Ai;
using ServisTakip.Application.Depolar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application;

/// <summary>A2: öneri iş emrine kaydedilir (ilk öneri korunur), onaylı kategori ayrıca saklanır.</summary>
public class AiOneriServisiTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Oturum Resepsiyon = new(5, "resepsiyon", "R", Rol.Resepsiyon);
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);
    private static readonly Oturum Teknisyen7 = new(7, "tek7", "T7", Rol.Teknisyen);
    private static readonly Oturum Teknisyen8 = new(8, "tek8", "T8", Rol.Teknisyen);

    private sealed class SahteAi : IAiService
    {
        public Func<AiIstegi, string> Cevap { get; set; } = _ => """{"kategori":"Ekran"}""";

        public Action? CagriSirasindaYap { get; set; }

        public bool Hata { get; set; }

        public int CagriSayisi { get; private set; }

        public bool Etkin => true;

        public Task<string> JsonUretAsync(AiIstegi istek, CancellationToken ct = default)
        {
            CagriSayisi++;
            CagriSirasindaYap?.Invoke();
            return Hata ? Task.FromException<string>(new AiHatasi("baglanti yok")) : Task.FromResult(Cevap(istek));
        }
    }

    private sealed class SahteCalistirici(KilitliIsEmri kayit) : IKilitliIsEmriCalistirici
    {
        public int CagriSayisi { get; private set; }

        public Task<T> CalistirAsync<T>(int isEmriId, Func<KilitliIsEmri, T> islem, CancellationToken ct = default)
        {
            CagriSayisi++;
            return Task.FromResult(islem(kayit));
        }
    }

    private sealed class SahteKategoriDeposu(params ArizaKategorisi[] liste) : IRepository<ArizaKategorisi>
    {
        public Task<ArizaKategorisi?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(liste.FirstOrDefault(k => k.Id == id));

        public Task<IReadOnlyList<ArizaKategorisi>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ArizaKategorisi>>(liste);

        public Task<ArizaKategorisi> AddAsync(ArizaKategorisi varlik, CancellationToken ct = default) => throw new NotSupportedException();

        public Task UpdateAsync(ArizaKategorisi varlik, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static ArizaKategorisi Kategori(int id, string ad, bool aktif = true)
    {
        var k = new ArizaKategorisi(ad, 2);
        IdAta(k, id);
        if (!aktif)
        {
            k.Pasiflestir();
        }

        return k;
    }

    private sealed class Ortam
    {
        public Ortam(string sikayet = "Ekran kirildi, 0532 123 45 67 arayin")
        {
            IsEmri = IsEmri.Ac("2026-000001", 10, 5, sikayet, true, true, 0m, false, Simdi.AddDays(-3));
            IdAta(IsEmri, 100);
            IsEmri.TeknisyenAta(7);

            Ai = new SahteAi();
            Calistirici = new SahteCalistirici(new KilitliIsEmri(IsEmri, [], [], []));
            Servis = new AiOneriServisi(
                new ArizaSiniflandirmaServisi(Ai),
                new SahteKategoriDeposu(Kategori(1, "Ekran"), Kategori(2, "Batarya"), Kategori(3, "Eski", aktif: false)),
                Calistirici);
        }

        public IsEmri IsEmri { get; }

        public SahteAi Ai { get; }

        public SahteCalistirici Calistirici { get; }

        public AiOneriServisi Servis { get; }

        public void Teslim()
        {
            IsEmri.DurumDegistir(IsEmriDurumu.Hazir, Rol.Yonetici, 1, Simdi.AddDays(-1), "test");
            IsEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Resepsiyon, 5, Simdi, bakiye: 0m);
        }
    }

    [Fact]
    public async Task OneriAl_validSuggestion_isRecordedOnWorkOrder()
    {
        var o = new Ortam();

        var sonuc = await o.Servis.OneriAlAsync(100, Resepsiyon);

        Assert.Equal(AiSonucDurumu.Onerildi, sonuc.Durum);
        Assert.Equal(1, sonuc.KategoriId);
        Assert.Equal(AiSonucDurumu.Onerildi, o.IsEmri.AiSonucDurumu);
        Assert.Equal(1, o.IsEmri.AiOnerilenKategoriId);
        Assert.Null(o.IsEmri.OnayliKategoriId); // öneri onay değildir
    }

    [Fact]
    public async Task OneriAl_sendsMaskedComplaint()
    {
        var o = new Ortam();
        string? gonderilen = null;
        o.Ai.Cevap = istek => { gonderilen = istek.KullaniciMetni; return """{"kategori":"Ekran"}"""; };

        await o.Servis.OneriAlAsync(100, Resepsiyon);

        Assert.NotNull(gonderilen);
        Assert.DoesNotContain("0532", gonderilen);
    }

    [Fact]
    public async Task OneriAl_unsure_isRecordedAsEminDegil()
    {
        var o = new Ortam();
        o.Ai.Cevap = _ => $$"""{"kategori":"{{ArizaSiniflandirmaServisi.EminDegilDegeri}}"}""";

        var sonuc = await o.Servis.OneriAlAsync(100, Resepsiyon);

        Assert.Equal(AiSonucDurumu.EminDegil, sonuc.Durum);
        Assert.Equal(AiSonucDurumu.EminDegil, o.IsEmri.AiSonucDurumu);
        Assert.Null(o.IsEmri.AiOnerilenKategoriId);
    }

    [Fact]
    public async Task OneriAl_providerDown_recordsKapaliAndAllowsLaterRetry()
    {
        var o = new Ortam();
        o.Ai.Hata = true;

        var ilk = await o.Servis.OneriAlAsync(100, Resepsiyon);

        Assert.Equal(AiSonucDurumu.Kapali, ilk.Durum);
        Assert.Equal(AiSonucDurumu.Kapali, o.IsEmri.AiSonucDurumu);

        o.Ai.Hata = false;
        var ikinci = await o.Servis.OneriAlAsync(100, Resepsiyon);

        Assert.Equal(AiSonucDurumu.Onerildi, ikinci.Durum);
        Assert.Equal(1, o.IsEmri.AiOnerilenKategoriId);
        Assert.Equal(2, o.Ai.CagriSayisi);
    }

    [Fact]
    public async Task OneriAl_existingSuggestion_isKeptAndAiNotCalledAgain()
    {
        var o = new Ortam();
        await o.Servis.OneriAlAsync(100, Resepsiyon);
        o.Ai.Cevap = _ => """{"kategori":"Batarya"}""";

        var ikinci = await o.Servis.OneriAlAsync(100, Resepsiyon);

        Assert.Equal(1, o.Ai.CagriSayisi);
        Assert.Equal(AiSonucDurumu.Onerildi, ikinci.Durum);
        Assert.Equal(1, ikinci.KategoriId); // ilk öneri korunur (A2)
        Assert.Equal(1, o.IsEmri.AiOnerilenKategoriId);
    }

    [Fact]
    public async Task OneriAl_suggestionRecordedMeanwhile_isNotOverwritten()
    {
        var o = new Ortam();
        // Ağ beklenirken başka bir kullanıcı önerisini kaydeder: AI çağrısı kilit dışında yapıldığı için bu mümkün.
        o.Ai.CagriSirasindaYap = () => o.IsEmri.AiSonucuKaydet(AiSonucDurumu.Onerildi, 2);

        var sonuc = await o.Servis.OneriAlAsync(100, Resepsiyon);

        Assert.Equal(2, o.IsEmri.AiOnerilenKategoriId);
        Assert.Equal(2, sonuc.KategoriId);
    }

    [Fact]
    public async Task OneriAl_deliveredOrder_isRejectedBeforeCallingAi()
    {
        var o = new Ortam();
        o.Teslim();

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.OneriAlAsync(100, Resepsiyon));

        Assert.Equal(0, o.Ai.CagriSayisi);
    }

    [Fact]
    public async Task OneriAl_technicianOnlyOnOwnOrder()
    {
        var o = new Ortam();

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.OneriAlAsync(100, Teknisyen8));
        Assert.Equal(0, o.Ai.CagriSayisi);

        var sonuc = await o.Servis.OneriAlAsync(100, Teknisyen7);
        Assert.Equal(AiSonucDurumu.Onerildi, sonuc.Durum);
    }

    [Fact]
    public async Task OneriAl_managerAllowedOnAnyOrder()
    {
        var o = new Ortam();

        var sonuc = await o.Servis.OneriAlAsync(100, Yonetici);

        Assert.Equal(AiSonucDurumu.Onerildi, sonuc.Durum);
    }

    [Fact]
    public async Task KategoriOnayla_setsApprovedCategoryAndKeepsFirstSuggestion()
    {
        var o = new Ortam();
        await o.Servis.OneriAlAsync(100, Resepsiyon); // AI: Ekran (1)

        var sonuc = await o.Servis.KategoriOnaylaAsync(100, 2, Resepsiyon); // kullanıcı Batarya (2) olarak düzeltir

        Assert.Equal(2, sonuc.OnayliKategoriId);
        Assert.Equal(1, sonuc.AiOnerilenKategoriId); // rapor için modelin ilk önerisi korunur
    }

    [Fact]
    public async Task KategoriOnayla_worksWithoutAnySuggestion()
    {
        var o = new Ortam();

        var sonuc = await o.Servis.KategoriOnaylaAsync(100, 1, Resepsiyon);

        Assert.Equal(1, sonuc.OnayliKategoriId);
        Assert.Equal(AiSonucDurumu.Cagrilmadi, sonuc.AiSonucDurumu);
        Assert.Equal(0, o.Ai.CagriSayisi);
    }

    [Theory]
    [InlineData(3)] // pasif
    [InlineData(99)] // yok
    public async Task KategoriOnayla_inactiveOrUnknownCategory_isRejected(int kategoriId)
    {
        var o = new Ortam();

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.KategoriOnaylaAsync(100, kategoriId, Resepsiyon));

        Assert.Null(o.IsEmri.OnayliKategoriId);
        Assert.Equal(0, o.Calistirici.CagriSayisi);
    }

    [Fact]
    public async Task KategoriOnayla_technicianOnlyOnOwnOrder()
    {
        var o = new Ortam();

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.KategoriOnaylaAsync(100, 1, Teknisyen8));

        Assert.Null(o.IsEmri.OnayliKategoriId);
    }

    [Fact]
    public async Task KategoriOnayla_deliveredOrder_isRejected()
    {
        var o = new Ortam();
        o.Teslim();

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.KategoriOnaylaAsync(100, 1, Resepsiyon));
    }

    [Fact]
    public async Task NullSession_isRejected()
    {
        var o = new Ortam();

        await Assert.ThrowsAsync<ArgumentNullException>(() => o.Servis.OneriAlAsync(100, null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => o.Servis.KategoriOnaylaAsync(100, 1, null!));
    }
}
