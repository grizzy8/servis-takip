using ServisTakip.Application.Depolar;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application;

public class KatalogServisiTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);
    private static readonly Oturum Resepsiyon = new(5, "resp", "R", Rol.Resepsiyon);

    private sealed class ParcaDeposu : IParcaDeposu
    {
        public List<Parca> Liste { get; } = [];
        private int _id;

        public Task<Parca?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(Liste.SingleOrDefault(p => p.Id == id));
        public Task<IReadOnlyList<Parca>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Parca>>([.. Liste]);

        public Task<Parca> AddAsync(Parca varlik, CancellationToken ct = default)
        {
            IdAta(varlik, ++_id);
            Liste.Add(varlik);
            return Task.FromResult(varlik);
        }

        public Task UpdateAsync(Parca varlik, CancellationToken ct = default) => Task.CompletedTask;

        public Task<StokHareketi> StokIslemiAsync(int parcaId, Func<Parca, StokHareketi> islem, CancellationToken ct = default)
        {
            var parca = Liste.SingleOrDefault(p => p.Id == parcaId) ?? throw new DomainKuraliException("Parça bulunamadı.");
            return Task.FromResult(islem(parca));
        }

        public Task<IReadOnlyList<Parca>> KritikStoktakilerAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Parca>>([.. Liste.Where(p => p.Aktif && p.KritikStoktaMi)]);
    }

    private sealed class HizmetDeposu : IRepository<HizmetKalemi>
    {
        public List<HizmetKalemi> Liste { get; } = [];
        private int _id;

        public Task<HizmetKalemi?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(Liste.SingleOrDefault(h => h.Id == id));
        public Task<IReadOnlyList<HizmetKalemi>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<HizmetKalemi>>([.. Liste]);

        public Task<HizmetKalemi> AddAsync(HizmetKalemi varlik, CancellationToken ct = default)
        {
            IdAta(varlik, ++_id);
            Liste.Add(varlik);
            return Task.FromResult(varlik);
        }

        public Task UpdateAsync(HizmetKalemi varlik, CancellationToken ct = default) => Task.CompletedTask;
    }

    private static readonly SahteKategoriParcaEslemeleri Eslemeler = new();

    private static (KatalogServisi Servis, ParcaDeposu Parcalar, HizmetDeposu Hizmetler) Kur()
    {
        var p = new ParcaDeposu();
        var h = new HizmetDeposu();
        Eslemeler.Liste.Clear();
        return (new KatalogServisi(p, h, Eslemeler, new SabitZaman(Simdi)), p, h);
    }

    [Fact]
    public async Task ParcalariListele_manager_getsAllPartsIncludingPassiveOrderedByName()
    {
        var (servis, _, _) = Kur();
        await servis.ParcaEkleAsync("Pil", "Batarya", 300m, 2, 60, Yonetici);
        var eski = await servis.ParcaEkleAsync("Ekran", "Ekran", 1000m, 2, 90, Yonetici);
        await servis.ParcaPasiflestirAsync(eski.Id, Yonetici);

        var liste = await servis.ParcalariListeleAsync(Yonetici);

        Assert.Equal([("Ekran", false), ("Pil", true)], liste.Select(p => (p.Ad, p.Aktif)));
    }

    [Fact]
    public async Task HizmetleriListele_manager_getsAllServicesIncludingPassiveOrderedByName()
    {
        var (servis, _, _) = Kur();
        await servis.HizmetEkleAsync("Temizlik", 100m, 0, Yonetici);
        var eski = await servis.HizmetEkleAsync("Anakart onarımı", 800m, 90, Yonetici);
        await servis.HizmetPasiflestirAsync(eski.Id, Yonetici);

        var liste = await servis.HizmetleriListeleAsync(Yonetici);

        Assert.Equal([("Anakart onarımı", false), ("Temizlik", true)], liste.Select(h => (h.Ad, h.Aktif)));
    }

    [Fact]
    public async Task ParcaTurleri_unionOfCategoryMappingsAndExistingPartTypes_distinctAndSorted()
    {
        var (servis, _, _) = Kur();
        Eslemeler.Tohumla(1, "Ekran");
        Eslemeler.Tohumla(2, "Batarya");
        Eslemeler.Tohumla(3, "ekran"); // büyük/küçük harf farkı aynı tür sayılır
        await servis.ParcaEkleAsync("Kasa", "Kasa", 50m, 1, 0, Yonetici);
        await servis.ParcaEkleAsync("Ekran paneli", "Ekran", 1000m, 1, 90, Yonetici);

        var turler = await servis.ParcaTurleriAsync(Yonetici);

        Assert.Equal(["Batarya", "Ekran", "Kasa"], turler);
    }

    [Fact]
    public async Task Listeleme_nonManager_isRefused()
    {
        var (servis, _, _) = Kur();

        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.ParcalariListeleAsync(Resepsiyon));
        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.HizmetleriListeleAsync(Resepsiyon));
        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.ParcaTurleriAsync(Resepsiyon));
    }

    [Fact]
    public async Task ParcaEkle_createsActivePartWithZeroStock()
    {
        var (servis, parcalar, _) = Kur();

        var parca = await servis.ParcaEkleAsync("Ekran", "Ekran", 1000m, 2, 90, Yonetici, "iPhone 13");

        Assert.Same(parca, Assert.Single(parcalar.Liste));
        Assert.Equal((0, true, 1000m, 2), (parca.StokMiktari, parca.Aktif, parca.BirimFiyat, parca.KritikStokEsigi));
    }

    [Fact]
    public async Task StokGirisiVeDuzeltme_changeStockAndReturnMovementWithTimeAndUser()
    {
        var (servis, _, _) = Kur();
        var parca = await servis.ParcaEkleAsync("Batarya", "Batarya", 400m, 1, 30, Yonetici);

        var giris = await servis.StokGirisiAsync(parca.Id, 10, Yonetici, "Tedarikçi A");
        var duzeltme = await servis.StokDuzeltmesiAsync(parca.Id, -3, Yonetici, "Sayım farkı");

        Assert.Equal(7, parca.StokMiktari);
        Assert.Equal((10, 1, Simdi), (giris.Miktar, giris.KullaniciId, giris.Tarih));
        Assert.Equal(-3, duzeltme.Miktar);
    }

    [Fact]
    public async Task StokDuzeltme_belowZero_isRejected()
    {
        var (servis, _, _) = Kur();
        var parca = await servis.ParcaEkleAsync("Batarya", "Batarya", 400m, 1, 30, Yonetici);
        await servis.StokGirisiAsync(parca.Id, 2, Yonetici);

        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.StokDuzeltmesiAsync(parca.Id, -3, Yonetici));

        Assert.Equal(2, parca.StokMiktari);
    }

    [Fact]
    public async Task ParcaGuncelle_changesCardButNotStock_andPassiveToggles()
    {
        var (servis, _, _) = Kur();
        var parca = await servis.ParcaEkleAsync("Ekran", "Ekran", 1000m, 2, 90, Yonetici);
        await servis.StokGirisiAsync(parca.Id, 5, Yonetici);

        await servis.ParcaGuncelleAsync(parca.Id, "Ekran OLED", "Ekran", "iPhone 13", 1200m, 3, 60, Yonetici);
        await servis.ParcaPasiflestirAsync(parca.Id, Yonetici);

        Assert.Equal(("Ekran OLED", 1200m, 3, 60, 5, false), (parca.Ad, parca.BirimFiyat, parca.KritikStokEsigi, parca.VarsayilanGarantiGun, parca.StokMiktari, parca.Aktif));
        await servis.ParcaAktiflestirAsync(parca.Id, Yonetici);
        Assert.True(parca.Aktif);
    }

    [Fact]
    public async Task KritikStoktakiler_listsActivePartsAtOrBelowThreshold()
    {
        var (servis, _, _) = Kur();
        var az = await servis.ParcaEkleAsync("Az", "Ekran", 1m, 5, 30, Yonetici);
        var esit = await servis.ParcaEkleAsync("Eşit", "Ekran", 1m, 5, 30, Yonetici);
        var cok = await servis.ParcaEkleAsync("Çok", "Ekran", 1m, 5, 30, Yonetici);
        var pasif = await servis.ParcaEkleAsync("Pasif", "Ekran", 1m, 5, 30, Yonetici);
        await servis.StokGirisiAsync(az.Id, 4, Yonetici);
        await servis.StokGirisiAsync(esit.Id, 5, Yonetici);
        await servis.StokGirisiAsync(cok.Id, 6, Yonetici);
        await servis.ParcaPasiflestirAsync(pasif.Id, Yonetici);

        var liste = await servis.KritikStoktakilerAsync(Yonetici);

        Assert.Equal([az.Id, esit.Id], liste.Select(p => p.Id));
    }

    [Fact]
    public async Task Hizmet_addUpdatePassiveAndReactivate()
    {
        var (servis, _, hizmetler) = Kur();

        var h = await servis.HizmetEkleAsync("Ekran işçiliği", 300m, 30, Yonetici);
        await servis.HizmetGuncelleAsync(h.Id, "Ekran işçiliği", 350m, 45, Yonetici);
        await servis.HizmetPasiflestirAsync(h.Id, Yonetici);

        Assert.Same(h, Assert.Single(hizmetler.Liste));
        Assert.Equal((350m, 45, false), (h.VarsayilanUcret, h.VarsayilanGarantiGun, h.Aktif));
        await servis.HizmetAktiflestirAsync(h.Id, Yonetici);
        Assert.True(h.Aktif);
    }

    [Fact]
    public async Task NonManager_isRefusedForEveryCatalogOperation()
    {
        var (servis, parcalar, hizmetler) = Kur();

        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.ParcaEkleAsync("X", "T", 1m, 1, 1, Resepsiyon));
        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.StokGirisiAsync(1, 1, Resepsiyon));
        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.StokDuzeltmesiAsync(1, 1, Resepsiyon));
        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.ParcaPasiflestirAsync(1, Resepsiyon));
        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.HizmetEkleAsync("X", 1m, 1, Resepsiyon));
        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.HizmetPasiflestirAsync(1, Resepsiyon));
        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.KritikStoktakilerAsync(Resepsiyon));
        Assert.Empty(parcalar.Liste);
        Assert.Empty(hizmetler.Liste);
    }

    [Fact]
    public async Task UnknownIds_reportNotFound()
    {
        var (servis, _, _) = Kur();

        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.ParcaPasiflestirAsync(404, Yonetici));
        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => servis.HizmetPasiflestirAsync(404, Yonetici));

        Assert.Contains("bulunamadı", hata.Message);
    }
}
