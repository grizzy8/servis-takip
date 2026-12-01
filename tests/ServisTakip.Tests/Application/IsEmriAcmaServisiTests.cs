using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application;

public class IsEmriAcmaServisiTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private sealed class SahteMusteriDeposu(params Musteri[] liste) : IMusteriDeposu
    {
        public Task<Musteri?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(liste.FirstOrDefault(m => m.Id == id));
        public Task<IReadOnlyList<Musteri>> ListAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Musteri> AddAsync(Musteri v, CancellationToken ct = default) => throw new NotSupportedException();
        public Task UpdateAsync(Musteri v, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Musteri>> TelefonlaBulAsync(string t, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Musteri>> AraAsync(MusteriAramaSorgusu s, bool a, int e, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class SahteCihazDeposu(params Cihaz[] liste) : ICihazDeposu
    {
        public Task<Cihaz?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(liste.FirstOrDefault(c => c.Id == id));
        public Task<IReadOnlyList<Cihaz>> ListAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Cihaz> AddAsync(Cihaz v, CancellationToken ct = default) => throw new NotSupportedException();
        public Task UpdateAsync(Cihaz v, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Cihaz>> TekrarBulAsync(string? a, string? b, string? c, int? d, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Cihaz>> MusteriCihazlariAsync(int m, bool y, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class SahteIsEmriDeposu : IIsEmriDeposu
    {
        private readonly List<IsEmri> _liste = [];
        private long _sira;
        private int _sonId;

        public Dictionary<int, List<GarantiKalemi>> Kalemler { get; } = [];
        public int KayitSayisi => _liste.Count;

        public IsEmri Tohumla(IsEmri isEmri)
        {
            IdAta(isEmri, ++_sonId);
            _liste.Add(isEmri);
            return isEmri;
        }

        public Task<IsEmri?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(_liste.FirstOrDefault(i => i.Id == id));
        public Task<IReadOnlyList<IsEmri>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<IsEmri>>(_liste.ToList());
        public Task<IsEmri> AddAsync(IsEmri v, CancellationToken ct = default) => Task.FromResult(Tohumla(v));
        public Task UpdateAsync(IsEmri v, CancellationToken ct = default) => Task.CompletedTask;
        public Task<long> SiradakiNumaraAsync(CancellationToken ct = default) => Task.FromResult(++_sira);

        public Task<IReadOnlyList<GarantiKalemi>> GarantiKalemleriAsync(int isEmriId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<GarantiKalemi>>(Kalemler.GetValueOrDefault(isEmriId) ?? []);
    }

    private sealed class Ortam
    {
        public Ortam(bool musteriAktif = true, bool cihazAktif = true)
        {
            var musteri = new Musteri("Ali Veli", "5321234567");
            IdAta(musteri, 1);
            if (!musteriAktif) { musteri.Pasiflestir(); }

            Cihaz = new Telefon(1, "Apple", "iPhone");
            IdAta(Cihaz, 10);
            if (!cihazAktif) { Cihaz.Pasiflestir(); }

            DigerCihaz = new Telefon(1, "Samsung", "S21");
            IdAta(DigerCihaz, 11);

            Zaman = new SabitZaman(Simdi);
            Depo = new SahteIsEmriDeposu();
            Servis = new IsEmriAcmaServisi(Depo, new SahteCihazDeposu(Cihaz, DigerCihaz), new SahteMusteriDeposu(musteri), Zaman);
        }

        public Cihaz Cihaz { get; }
        public Cihaz DigerCihaz { get; }
        public SabitZaman Zaman { get; }
        public SahteIsEmriDeposu Depo { get; }
        public IsEmriAcmaServisi Servis { get; }

        public IsEmri Teslim(int cihazId, DateTime acilis, DateTime teslim, IsEmriSonucu sonuc = IsEmriSonucu.Onarildi)
        {
            var ie = IsEmri.Ac("2026-000900", cihazId, 1, "Ekran kırık", true, true, 0m, false, acilis);
            ie.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, 1, teslim, "test", sonuc, 0m);
            return Depo.Tohumla(ie);
        }
    }

    private static readonly Oturum Resepsiyon = new(5, "resepsiyon", "Resepsiyon", Rol.Resepsiyon);
    private static readonly Oturum Yonetici = new(1, "admin", "Admin", Rol.Yonetici);
    private static readonly Oturum Teknisyen = new(7, "teknisyen", "Teknisyen", Rol.Teknisyen);

    private static IsEmriAcmaIstegi Istek(int cihazId = 10, int? onceki = null) =>
        new(cihazId, "Ekran kırık", KilitHesapOnayi: true, VeriKaybiOnayi: true, MuayeneUcreti: 150m, MuayeneUcretiAlinir: true,
            Aksesuarlar: "Kılıf", OnDurum: "Çizik var", OncekiIsEmriId: onceki);

    [Theory]
    [MemberData(nameof(YetkiliOturumlar))]
    public async Task Ac_receptionOrManager_opensOrderWithNumberAndFirstHistoryRow(Oturum oturum)
    {
        var o = new Ortam();

        var sonuc = await o.Servis.AcAsync(Istek(), oturum);

        var ie = sonuc.IsEmri;
        Assert.Equal("2026-000001", ie.IsEmriNo);
        Assert.Equal(IsEmriDurumu.Beklemede, ie.Durum);
        Assert.Equal(oturum.KullaniciId, ie.OlusturanId);
        Assert.Equal(Simdi, ie.AcilisTarihi);
        Assert.Equal(150m, ie.MuayeneUcreti);
        Assert.True(ie.MuayeneUcretiAlinir);
        Assert.Single(ie.DurumGecmisi);
        Assert.Null(sonuc.OncekiGaranti);
        Assert.Equal(1, o.Depo.KayitSayisi);
    }

    public static TheoryData<Oturum> YetkiliOturumlar => new() { Resepsiyon, Yonetici };

    [Fact]
    public async Task Ac_technician_isRefusedWithClearMessage()
    {
        var o = new Ortam();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.AcAsync(Istek(), Teknisyen));

        Assert.Contains("Resepsiyon veya Yönetici", hata.Message);
        Assert.Equal(0, o.Depo.KayitSayisi);
    }

    [Fact]
    public async Task Ac_sequentialOrders_getConsecutiveNumbers_andYearFollowsTurkeyTime()
    {
        var o = new Ortam();
        var ilk = await o.Servis.AcAsync(Istek(), Resepsiyon);
        o.Zaman.Simdi = new DateTime(2026, 12, 31, 21, 30, 0, DateTimeKind.Utc);

        var yilSonu = await o.Servis.AcAsync(Istek(), Resepsiyon);

        Assert.Equal("2026-000001", ilk.IsEmri.IsEmriNo);
        Assert.Equal("2027-000002", yilSonu.IsEmri.IsEmriNo);
    }

    [Fact]
    public async Task Ac_unknownDevice_throws()
    {
        var o = new Ortam();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.AcAsync(Istek(cihazId: 99), Resepsiyon));

        Assert.Contains("Cihaz bulunamadı", hata.Message);
    }

    [Fact]
    public async Task Ac_inactiveDeviceOrCustomer_throwsAndSavesNothing()
    {
        var pasifCihaz = new Ortam(cihazAktif: false);
        var pasifMusteri = new Ortam(musteriAktif: false);

        await Assert.ThrowsAsync<DomainKuraliException>(() => pasifCihaz.Servis.AcAsync(Istek(), Resepsiyon));
        await Assert.ThrowsAsync<DomainKuraliException>(() => pasifMusteri.Servis.AcAsync(Istek(), Resepsiyon));

        Assert.Equal(0, pasifCihaz.Depo.KayitSayisi);
        Assert.Equal(0, pasifMusteri.Depo.KayitSayisi);
    }

    [Fact]
    public async Task Ac_invalidInput_throwsDomainRuleBeforeConsumingNothingElse()
    {
        var o = new Ortam();

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.AcAsync(Istek() with { ArizaSikayeti = " " }, Resepsiyon));
        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.AcAsync(Istek() with { MuayeneUcreti = -1m }, Resepsiyon));

        Assert.Equal(0, o.Depo.KayitSayisi);
    }

    [Fact]
    public async Task Ac_withPreviousOrderInWarranty_linksAndReturnsWarrantyInfo()
    {
        var o = new Ortam();
        var onceki = o.Teslim(10, Simdi.AddDays(-40), Simdi.AddDays(-10));
        o.Depo.Kalemler[onceki.Id] = [new GarantiKalemi("Ekran", 30), new GarantiKalemi("İşçilik", 0)];

        var sonuc = await o.Servis.AcAsync(Istek(onceki: onceki.Id), Resepsiyon);

        Assert.Equal(onceki.Id, sonuc.IsEmri.OncekiIsEmriId);
        var garanti = sonuc.OncekiGaranti!;
        Assert.True(garanti.Gosterilir);
        Assert.True(garanti.Kapsamda);
        Assert.Equal(onceki.TeslimTarihi!.Value.AddDays(30), garanti.Satirlar.Single(s => s.Ad == "Ekran").Bitis);
        Assert.Null(garanti.Satirlar.Single(s => s.Ad == "İşçilik").Bitis);
    }

    [Fact]
    public async Task Ac_previousOrderWarrantyExpired_stillLinksButNotCovered()
    {
        var o = new Ortam();
        var onceki = o.Teslim(10, Simdi.AddDays(-200), Simdi.AddDays(-100));
        o.Depo.Kalemler[onceki.Id] = [new GarantiKalemi("Ekran", 30)];

        var sonuc = await o.Servis.AcAsync(Istek(onceki: onceki.Id), Resepsiyon);

        Assert.True(sonuc.OncekiGaranti!.Gosterilir);
        Assert.False(sonuc.OncekiGaranti.Kapsamda);
    }

    [Theory]
    [InlineData(IsEmriSonucu.Onarilamadi)]
    [InlineData(IsEmriSonucu.Iptal)]
    public async Task Ac_previousOrderNotRepaired_showsNoWarranty(IsEmriSonucu sonucTuru)
    {
        var o = new Ortam();
        var onceki = o.Teslim(10, Simdi.AddDays(-40), Simdi.AddDays(-10), sonucTuru);
        o.Depo.Kalemler[onceki.Id] = [new GarantiKalemi("Ekran", 90)];

        var sonuc = await o.Servis.AcAsync(Istek(onceki: onceki.Id), Resepsiyon);

        Assert.False(sonuc.OncekiGaranti!.Gosterilir);
        Assert.False(sonuc.OncekiGaranti.Kapsamda);
        Assert.Empty(sonuc.OncekiGaranti.Satirlar);
    }

    [Fact]
    public async Task Ac_previousOrderOfAnotherDevice_isRejected()
    {
        var o = new Ortam();
        var baskaCihaz = o.Teslim(11, Simdi.AddDays(-40), Simdi.AddDays(-10));

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.AcAsync(Istek(onceki: baskaCihaz.Id), Resepsiyon));

        Assert.Contains("aynı cihaza", hata.Message);
        Assert.Equal(1, o.Depo.KayitSayisi);
    }

    [Fact]
    public async Task Ac_previousOrderNotDelivered_isRejected()
    {
        var o = new Ortam();
        var acik = o.Depo.Tohumla(IsEmri.Ac("2026-000800", 10, 1, "x", true, true, 0m, false, Simdi.AddDays(-5)));

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.AcAsync(Istek(onceki: acik.Id), Resepsiyon));

        Assert.Contains("Teslim Edildi", hata.Message);
    }

    [Fact]
    public async Task Ac_unknownPreviousOrder_isRejected()
    {
        var o = new Ortam();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.AcAsync(Istek(onceki: 404), Resepsiyon));

        Assert.Contains("Önceki iş emri bulunamadı", hata.Message);
    }

    [Fact]
    public async Task OncekiniDegerlendir_returnsWarrantyForSelectionTimeDisplay()
    {
        var o = new Ortam();
        var onceki = o.Teslim(10, Simdi.AddDays(-40), Simdi.AddDays(-10));
        o.Depo.Kalemler[onceki.Id] = [new GarantiKalemi("Batarya", 60)];

        var garanti = await o.Servis.OncekiniDegerlendirAsync(10, onceki.Id);

        Assert.True(garanti.Kapsamda);
    }
}
