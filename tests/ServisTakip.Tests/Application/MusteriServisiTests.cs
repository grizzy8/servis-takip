using ServisTakip.Application.Musteriler;
using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Application;

public class MusteriServisiTests
{
    private sealed class SahteDepo : IMusteriDeposu
    {
        private readonly List<Musteri> _liste = [];
        private int _sonId;

        public int KayitSayisi => _liste.Count;
        public MusteriAramaSorgusu? SonSorgu { get; private set; }
        public bool? SonYalnizcaAktif { get; private set; }

        public Task<Musteri?> GetByIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(_liste.FirstOrDefault(m => m.Id == id));

        public Task<IReadOnlyList<Musteri>> ListAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Musteri>>(_liste.ToList());

        public Task<Musteri> AddAsync(Musteri varlik, CancellationToken ct = default)
        {
            typeof(Musteri).GetProperty(nameof(Musteri.Id))!.SetValue(varlik, ++_sonId);
            _liste.Add(varlik);
            return Task.FromResult(varlik);
        }

        public Task UpdateAsync(Musteri varlik, CancellationToken ct = default) => Task.CompletedTask;

        public Task<IReadOnlyList<Musteri>> TelefonlaBulAsync(string telefonNorm, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Musteri>>(_liste.Where(m => m.TelefonNorm == telefonNorm).ToList());

        public Task<IReadOnlyList<Musteri>> AraAsync(MusteriAramaSorgusu sorgu, bool yalnizcaAktif, int enCok, CancellationToken ct = default)
        {
            SonSorgu = sorgu;
            SonYalnizcaAktif = yalnizcaAktif;
            return Task.FromResult<IReadOnlyList<Musteri>>([]);
        }

        public Musteri Tohumla(string ad, string telefon)
        {
            var m = new Musteri(ad, telefon);
            typeof(Musteri).GetProperty(nameof(Musteri.Id))!.SetValue(m, ++_sonId);
            _liste.Add(m);
            return m;
        }
    }

    private static (MusteriServisi Servis, SahteDepo Depo) Kur() { var d = new SahteDepo(); return (new MusteriServisi(d), d); }

    [Fact]
    public async Task Ekle_newPhone_savesAndReturnsCustomerWithoutWarning()
    {
        var (servis, depo) = Kur();

        var sonuc = await servis.EkleAsync("Ali Veli", "0532 123 45 67", "ali@example.com", "VIP");

        Assert.True(sonuc.Kaydedildi);
        Assert.Empty(sonuc.AyniTelefonluMusteriler);
        Assert.Equal("5321234567", sonuc.Musteri!.TelefonNorm);
        Assert.Equal("ali@example.com", sonuc.Musteri.Eposta);
        Assert.Equal(1, depo.KayitSayisi);
    }

    [Theory]
    [InlineData("0532 123 45 67")]
    [InlineData("+90 532 123 45 67")]
    [InlineData("5321234567")]
    public async Task Ekle_samePhoneInAnyFormat_warnsAndDoesNotSaveUntilConfirmed(string ikinciTelefon)
    {
        var (servis, depo) = Kur();
        var ilk = depo.Tohumla("Ali Veli", "0532 123 45 67");

        var sonuc = await servis.EkleAsync("Veli Ali", ikinciTelefon);

        Assert.False(sonuc.Kaydedildi);
        Assert.Null(sonuc.Musteri);
        Assert.Same(ilk, Assert.Single(sonuc.AyniTelefonluMusteriler));
        Assert.Equal(1, depo.KayitSayisi);
    }

    [Fact]
    public async Task Ekle_samePhoneWithConfirmation_savesSecondCustomer()
    {
        var (servis, depo) = Kur();
        depo.Tohumla("Ali Veli", "5321234567");

        var sonuc = await servis.EkleAsync("Veli Ali", "0532 123 45 67", tekrarTelefonuOnayla: true);

        Assert.True(sonuc.Kaydedildi);
        Assert.Equal(2, depo.KayitSayisi);
    }

    [Fact]
    public async Task Ekle_invalidInput_throwsDomainRuleAndSavesNothing()
    {
        var (servis, depo) = Kur();

        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.EkleAsync(" ", "5321234567"));
        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.EkleAsync("Ali", "telefon yok"));

        Assert.Equal(0, depo.KayitSayisi);
    }

    [Fact]
    public async Task Guncelle_ownPhoneUnchanged_doesNotWarnAboutItself()
    {
        var (servis, depo) = Kur();
        var ali = depo.Tohumla("Ali Veli", "5321234567");

        var sonuc = await servis.GuncelleAsync(ali.Id, "Ali Veli Yeni", "0532 123 45 67");

        Assert.True(sonuc.Kaydedildi);
        Assert.Empty(sonuc.AyniTelefonluMusteriler);
        Assert.Equal("Ali Veli Yeni", ali.AdSoyad);
    }

    [Fact]
    public async Task Guncelle_phoneOfAnotherCustomer_warnsUntilConfirmed()
    {
        var (servis, depo) = Kur();
        var ali = depo.Tohumla("Ali", "5321234567");
        var veli = depo.Tohumla("Veli", "5559998877");

        var sonuc = await servis.GuncelleAsync(veli.Id, "Veli", "0532 123 45 67");

        Assert.False(sonuc.Kaydedildi);
        Assert.Same(ali, Assert.Single(sonuc.AyniTelefonluMusteriler));

        var onayli = await servis.GuncelleAsync(veli.Id, "Veli", "0532 123 45 67", tekrarTelefonuOnayla: true);

        Assert.True(onayli.Kaydedildi);
        Assert.Equal("5321234567", veli.TelefonNorm);
    }

    [Fact]
    public async Task Guncelle_unknownId_throwsDomainRule()
    {
        var (servis, _) = Kur();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => servis.GuncelleAsync(99, "Ali", "5321234567"));

        Assert.Contains("bulunamadı", hata.Message);
    }

    [Fact]
    public async Task Ara_parsesQueryAndDefaultsToActiveOnly()
    {
        var (servis, depo) = Kur();

        await servis.AraAsync("IŞIK");

        Assert.Equal(MusteriAramaTuru.Ad, depo.SonSorgu!.Tur);
        Assert.Equal("isik", depo.SonSorgu.Deger);
        Assert.True(depo.SonYalnizcaAktif);

        await servis.AraAsync("0532", yalnizcaAktif: false);

        Assert.Equal(MusteriAramaTuru.Telefon, depo.SonSorgu.Tur);
        Assert.False(depo.SonYalnizcaAktif);
    }
}
