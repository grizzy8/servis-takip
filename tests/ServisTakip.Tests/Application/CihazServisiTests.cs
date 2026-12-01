using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.Musteriler;
using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Application;

public class CihazServisiTests
{
    // Id'nin private set'i taban sinifta (Cihaz) tanimli; turetilmis tipten bulunamaz, bu yuzden hiyerarsi taranir.
    private static void IdAta(object varlik, int id)
    {
        for (var tip = varlik.GetType(); tip is not null; tip = tip.BaseType)
        {
            var ozellik = tip.GetProperty("Id", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly);
            if (ozellik is not null)
            {
                ozellik.SetValue(varlik, id);
                return;
            }
        }

        throw new InvalidOperationException("Id ozelligi bulunamadi.");
    }

    private sealed class SahteMusteriDeposu(params Musteri[] musteriler) : IMusteriDeposu
    {
        public Task<Musteri?> GetByIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(musteriler.FirstOrDefault(m => m.Id == id));

        public Task<IReadOnlyList<Musteri>> ListAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Musteri> AddAsync(Musteri varlik, CancellationToken ct = default) => throw new NotSupportedException();
        public Task UpdateAsync(Musteri varlik, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Musteri>> TelefonlaBulAsync(string t, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Musteri>> AraAsync(MusteriAramaSorgusu s, bool a, int e, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class SahteCihazDeposu : ICihazDeposu
    {
        private readonly List<Cihaz> _liste = [];
        private int _sonId;

        public int KayitSayisi => _liste.Count;

        public Cihaz Tohumla(Cihaz cihaz)
        {
            IdAta(cihaz, ++_sonId);
            _liste.Add(cihaz);
            return cihaz;
        }

        public Task<Cihaz?> GetByIdAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(_liste.FirstOrDefault(c => c.Id == id));

        public Task<IReadOnlyList<Cihaz>> ListAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Cihaz>>(_liste.ToList());

        public Task<Cihaz> AddAsync(Cihaz varlik, CancellationToken ct = default) => Task.FromResult(Tohumla(varlik));

        public Task UpdateAsync(Cihaz varlik, CancellationToken ct = default) => Task.CompletedTask;

        public Task<IReadOnlyList<Cihaz>> TekrarBulAsync(string? imei1, string? imei2, string? seriNo, int? haricCihazId, CancellationToken ct = default)
        {
            var imeiler = new[] { imei1, imei2 }.Where(i => i is not null).ToList();
            var bulunan = _liste.Where(c => c.Id != haricCihazId
                && ((seriNo is not null && c.SeriNo == seriNo)
                    || (c is Telefon t && (imeiler.Contains(t.Imei1) || imeiler.Contains(t.Imei2)))));
            return Task.FromResult<IReadOnlyList<Cihaz>>(bulunan.ToList());
        }

        public Task<IReadOnlyList<Cihaz>> MusteriCihazlariAsync(int musteriId, bool yalnizcaAktif, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Cihaz>>(_liste.Where(c => c.MusteriId == musteriId && (!yalnizcaAktif || c.Aktif)).ToList());
    }

    private static Musteri AktifMusteri(int id)
    {
        var m = new Musteri("Ali Veli", "5321234567");
        IdAta(m, id);
        return m;
    }

    private static (CihazServisi Servis, SahteCihazDeposu Depo) Kur(params Musteri[] musteriler)
    {
        var depo = new SahteCihazDeposu();
        return (new CihazServisi(depo, new SahteMusteriDeposu(musteriler)), depo);
    }

    [Fact]
    public async Task TelefonEkle_valid_savesWithNormalizedImeiAndOwner()
    {
        var (servis, depo) = Kur(AktifMusteri(1));

        var sonuc = await servis.TelefonEkleAsync(1, "Apple", "iPhone 13", "35-123456 789012 3", " 3512345678901 24 ");

        var telefon = Assert.IsType<Telefon>(sonuc.Cihaz);
        Assert.Equal(1, telefon.MusteriId);
        Assert.Equal("3512345678901 23".Replace(" ", ""), telefon.Imei1);
        Assert.Equal("351234567890124", telefon.Imei2);
        Assert.Empty(sonuc.TekrarEdenCihazlar);
        Assert.Equal(1, depo.KayitSayisi);
    }

    [Fact]
    public async Task BilgisayarEkle_normalizesSerialNumber()
    {
        var (servis, _) = Kur(AktifMusteri(1));

        var sonuc = await servis.BilgisayarEkleAsync(1, "Lenovo", "T14", "  abc123 ", "16 GB RAM");

        var pc = Assert.IsType<Bilgisayar>(sonuc.Cihaz);
        Assert.Equal("ABC123", pc.SeriNo);
        Assert.Equal("16 GB RAM", pc.DonanimNotu);
    }

    [Fact]
    public async Task Ekle_unknownCustomer_throws()
    {
        var (servis, depo) = Kur();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => servis.TelefonEkleAsync(5, "Apple", "X"));

        Assert.Contains("Müşteri bulunamadı", hata.Message);
        Assert.Equal(0, depo.KayitSayisi);
    }

    [Fact]
    public async Task Ekle_inactiveCustomer_throwsBecauseInactiveCannotGetNewRecords()
    {
        var pasif = AktifMusteri(1);
        pasif.Pasiflestir();
        var (servis, depo) = Kur(pasif);

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => servis.BilgisayarEkleAsync(1, "Lenovo", "T14"));

        Assert.Contains("Pasif müşteriye", hata.Message);
        Assert.Equal(0, depo.KayitSayisi);
    }

    [Fact]
    public async Task TelefonEkle_sameImeiAsEitherSlot_warnsUntilConfirmed()
    {
        var (servis, depo) = Kur(AktifMusteri(1));
        var ilk = depo.Tohumla(new Telefon(1, "Apple", "iPhone", "111111111111111", "222222222222222"));

        var birinciyeKarsi = await servis.TelefonEkleAsync(1, "Apple", "iPhone", "222222222222222");
        var onayli = await servis.TelefonEkleAsync(1, "Apple", "iPhone", "222222222222222", tekrarOnayla: true);

        Assert.False(birinciyeKarsi.Kaydedildi);
        Assert.Same(ilk, Assert.Single(birinciyeKarsi.TekrarEdenCihazlar));
        Assert.True(onayli.Kaydedildi);
    }

    [Fact]
    public async Task BilgisayarEkle_sameSerialDifferentCase_warns()
    {
        var (servis, depo) = Kur(AktifMusteri(1));
        depo.Tohumla(new Bilgisayar(1, "Lenovo", "T14", "SN-1"));

        var sonuc = await servis.BilgisayarEkleAsync(1, "Dell", "XPS", " sn-1 ");

        Assert.False(sonuc.Kaydedildi);
        Assert.Single(sonuc.TekrarEdenCihazlar);
    }

    [Fact]
    public async Task Ekle_noIdentifiers_neverWarns()
    {
        var (servis, depo) = Kur(AktifMusteri(1));
        depo.Tohumla(new Bilgisayar(1, "Lenovo", "T14"));

        var sonuc = await servis.BilgisayarEkleAsync(1, "Dell", "XPS");

        Assert.True(sonuc.Kaydedildi);
    }

    [Fact]
    public async Task TelefonGuncelle_keepingOwnImei_doesNotWarnAboutItself_andOwnerNeverChanges()
    {
        var (servis, depo) = Kur(AktifMusteri(1));
        var telefon = (Telefon)depo.Tohumla(new Telefon(1, "Apple", "iPhone", "111111111111111"));

        var sonuc = await servis.TelefonGuncelleAsync(telefon.Id, "Apple", "iPhone 14", "111111111111111", null, null);

        Assert.True(sonuc.Kaydedildi);
        Assert.Equal("iPhone 14", telefon.Model);
        Assert.Equal(1, telefon.MusteriId);
    }

    [Fact]
    public async Task TelefonGuncelle_imeiOfAnotherDevice_warnsUntilConfirmed()
    {
        var (servis, depo) = Kur(AktifMusteri(1));
        var digeri = depo.Tohumla(new Telefon(1, "Apple", "A", "111111111111111"));
        var benim = (Telefon)depo.Tohumla(new Telefon(1, "Apple", "B", "999999999999999"));

        var uyari = await servis.TelefonGuncelleAsync(benim.Id, "Apple", "B", "111111111111111", null, null);
        var onayli = await servis.TelefonGuncelleAsync(benim.Id, "Apple", "B", "111111111111111", null, null, tekrarOnayla: true);

        Assert.False(uyari.Kaydedildi);
        Assert.Same(digeri, Assert.Single(uyari.TekrarEdenCihazlar));
        Assert.True(onayli.Kaydedildi);
    }

    [Fact]
    public async Task Guncelle_wrongDeviceKind_throws()
    {
        var (servis, depo) = Kur(AktifMusteri(1));
        var pc = depo.Tohumla(new Bilgisayar(1, "Lenovo", "T14"));

        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.TelefonGuncelleAsync(pc.Id, "A", "B", null, null, null));
        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.BilgisayarGuncelleAsync(999, "A", "B", null, null));
    }

    [Fact]
    public async Task MusteriCihazlari_listsOnlyThatCustomersDevices()
    {
        var (servis, depo) = Kur(AktifMusteri(1));
        depo.Tohumla(new Telefon(1, "Apple", "A"));
        depo.Tohumla(new Telefon(2, "Apple", "B"));

        var liste = await servis.MusteriCihazlariAsync(1);

        Assert.Equal("A", Assert.Single(liste).Model);
    }
}
