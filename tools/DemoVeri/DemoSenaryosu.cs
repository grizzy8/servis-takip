using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Enums;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.DemoVeri;

/// <summary>
/// Uydurma servis geçmişi: kullanıcılar, katalog, müşteriler, cihazlar ve her durumda iş emirleri (son ~75 gün).
/// Her işlem gerçek servislerden geçer; böylece numara, geçmiş, stok hareketi ve kurallar uygulamayla aynı olur.
/// </summary>
internal sealed class DemoSenaryosu(IServiceProvider sp, AyarlanabilirZaman zaman, Oturum yon, string demoParola)
{
    private enum Asama { Beklemede, Atandi, Incelemede, OnayBekliyor, Onarimda, ParcaBekliyor, Hazir, Teslim, Onarilamadi, Iptal }

    private readonly DateTime _simdi = DateTime.UtcNow;
    private readonly IsEmriAcmaServisi _acma = sp.GetRequiredService<IsEmriAcmaServisi>();
    private readonly IsEmriIslemServisi _islem = sp.GetRequiredService<IsEmriIslemServisi>();
    private readonly IsEmriSorguServisi _sorgu = sp.GetRequiredService<IsEmriSorguServisi>();
    private readonly ParcaKullanimServisi _parcaIslem = sp.GetRequiredService<ParcaKullanimServisi>();
    private readonly HizmetKullanimServisi _hizmetIslem = sp.GetRequiredService<HizmetKullanimServisi>();
    private readonly OdemeServisi _odeme = sp.GetRequiredService<OdemeServisi>();
    private readonly KatalogServisi _katalog = sp.GetRequiredService<KatalogServisi>();
    private readonly IDbContextFactory<ServisTakipDbContext> _fabrika = sp.GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();

    private Oturum _resp = yon;
    private Oturum _tek1 = yon;
    private Oturum _tek2 = yon;
    private readonly List<int> _cihazlar = [];
    private readonly Dictionary<string, int> _parca = [];
    private readonly Dictionary<string, int> _hizmet = [];
    private readonly Dictionary<string, int> _kategori = [];
    private int _isEmriSayisi;

    public async Task CalistirAsync()
    {
        await KullanicilariKurAsync();
        await KatalogKurAsync();
        await MusteriVeCihazKurAsync();
        await IsEmirleriniKurAsync();
        await OzetYazAsync();
    }

    private async Task KullanicilariKurAsync()
    {
        var kul = sp.GetRequiredService<KullaniciYonetimServisi>();
        async Task<Oturum> Ekle(string kullaniciAdi, string adSoyad, Rol rol)
        {
            var k = await kul.EkleAsync(kullaniciAdi, demoParola, adSoyad, rol, yon);
            return new Oturum(k.Id, k.KullaniciAdi, k.AdSoyad, k.Rol);
        }

        _resp = await Ekle("demo.resepsiyon", "Selin Aydın (Resepsiyon)", Rol.Resepsiyon);
        _tek1 = await Ekle("demo.teknisyen1", "Kemal Çelik (Teknisyen)", Rol.Teknisyen);
        _tek2 = await Ekle("demo.teknisyen2", "Burcu Tan (Teknisyen)", Rol.Teknisyen);
        Console.WriteLine("Kullanıcılar: demo.resepsiyon, demo.teknisyen1, demo.teknisyen2 (hepsi aynı demo parolasıyla)");
    }

    private async Task KatalogKurAsync()
    {
        async Task Parca(string ad, string tur, decimal fiyat, int esik, int garanti, int stok, string? not = null)
        {
            var p = await _katalog.ParcaEkleAsync(ad, tur, fiyat, esik, garanti, yon, not);
            if (stok > 0)
            {
                await _katalog.StokGirisiAsync(p.Id, stok, yon, "açılış stoğu");
            }

            _parca[ad] = p.Id;
        }

        await Parca("iPhone 13 ekran paneli", "Ekran", 3200m, 2, 90, 6, "iPhone 13");
        await Parca("Galaxy A54 ekran paneli", "Ekran", 2400m, 2, 90, 5, "Galaxy A54");
        await Parca("Telefon bataryası (uyumlu)", "Batarya", 450m, 3, 60, 8);
        await Parca("Şarj soketi kartı", "Şarj soketi", 280m, 2, 30, 7);
        await Parca("Anakart (yenilenmiş)", "Anakart", 2800m, 1, 90, 4);
        await Parca("Laptop bataryası", "Batarya", 900m, 2, 60, 5);
        await Parca("Eski model ekran", "Ekran", 800m, 1, 30, 0);
        await _katalog.ParcaPasiflestirAsync(_parca["Eski model ekran"], yon);

        async Task Hizmet(string ad, decimal ucret, int garanti) => _hizmet[ad] = (await _katalog.HizmetEkleAsync(ad, ucret, garanti, yon)).Id;
        await Hizmet("İşçilik", 250m, 30);
        await Hizmet("Yazılım yükleme", 150m, 0);
        await Hizmet("Temizlik ve bakım", 120m, 0);
        await Hizmet("Veri aktarımı", 200m, 0);
        await Hizmet("Kampanya işçiliği (bitti)", 100m, 0);
        await _katalog.HizmetPasiflestirAsync(_hizmet["Kampanya işçiliği (bitti)"], yon);

        await using var baglam = await _fabrika.CreateDbContextAsync();
        foreach (var k in await baglam.ArizaKategorileri.AsNoTracking().ToListAsync())
        {
            _kategori[k.Ad] = k.Id;
        }
    }

    private async Task MusteriVeCihazKurAsync()
    {
        var musteri = sp.GetRequiredService<MusteriServisi>();
        var cihaz = sp.GetRequiredService<CihazServisi>();
        (string Ad, string Tel, string? Eposta)[] musteriler =
        [
            ("Ayşe Kaplan", "0532 555 00 01", "ayse.kaplan@example.com"),
            ("Mehmet Öztürk", "0533 555 00 02", null),
            ("Zeynep Arslan", "0535 555 00 03", "zeynep.arslan@example.com"),
            ("Ali Rıza Doğan", "0536 555 00 04", null),
            ("Fatma Yıldırım", "0537 555 00 05", "fatma.y@example.com"),
            ("Işık Şahin", "0538 555 00 06", null),
            ("Can Erdem", "0539 555 00 07", "can.erdem@example.com"),
            ("Deniz Korkmaz", "0541 555 00 08", null),
            ("Elif Güneş", "0542 555 00 09", "elif.gunes@example.com"),
            ("Burak Aksoy", "0543 555 00 10", null),
        ];
        (string Marka, string Model)[] telefonlar =
        [
            ("Apple", "iPhone 13"), ("Samsung", "Galaxy A54"), ("Apple", "iPhone 11"), ("Xiaomi", "Redmi Note 12"),
            ("Samsung", "Galaxy S22"), ("Apple", "iPhone 13"), ("Huawei", "P30 Lite"), ("Samsung", "Galaxy A54"),
        ];

        var musteriIdleri = new List<int>();
        foreach (var (ad, tel, eposta) in musteriler)
        {
            musteriIdleri.Add((await musteri.EkleAsync(ad, tel, eposta)).Musteri!.Id);
        }

        for (var i = 0; i < telefonlar.Length; i++)
        {
            var (marka, model) = telefonlar[i];
            _cihazlar.Add((await cihaz.TelefonEkleAsync(musteriIdleri[i], marka, model, GecerliImei(i + 1))).Cihaz!.Id);
        }

        _cihazlar.Add((await cihaz.TelefonEkleAsync(musteriIdleri[8], "Apple", "iPhone 12", GecerliImei(20))).Cihaz!.Id);
        _cihazlar.Add((await cihaz.TelefonEkleAsync(musteriIdleri[9], "Samsung", "Galaxy A34", GecerliImei(21))).Cihaz!.Id);
        _cihazlar.Add((await cihaz.BilgisayarEkleAsync(musteriIdleri[2], "Lenovo", "ThinkPad T14", "DEMO-PC-0001")).Cihaz!.Id);
        _cihazlar.Add((await cihaz.BilgisayarEkleAsync(musteriIdleri[3], "HP", "Pavilion 15", "DEMO-PC-0002")).Cihaz!.Id);
        Console.WriteLine($"Müşteri: {musteriIdleri.Count}, cihaz: {_cihazlar.Count}");
    }

    private async Task IsEmirleriniKurAsync()
    {
        // 0..7 telefon, 8-9 telefon, 10-11 bilgisayar
        const string Ekran = "Ekran";
        const string Batarya = "Batarya";
        string[] ekranIphone = ["iPhone 13 ekran paneli"];

        // Teslim edilmiş, onarılmış (Ekim-Aralık)
        var e1 = await Is(0, "Ekran kırık, dokunmatik çalışmıyor", 70, Asama.Teslim, _tek1, Ekran, ekranIphone, ["İşçilik"], aks: "Kılıf", ondurum: "Arka cam çizik");
        await Is(1, "Batarya çabuk bitiyor, şişme var", 55, Asama.Teslim, _tek2, Batarya, ["Telefon bataryası (uyumlu)"], ["İşçilik"]);
        await Is(2, "Şarj olmuyor", 40, Asama.Teslim, _tek1, "Şarj soketi", ["Şarj soketi kartı"], ["İşçilik"], kapora: 150m);
        await Is(11, "Pil şişti, kasa kalkıyor", 30, Asama.Teslim, _tek2, Batarya, ["Laptop bataryası"], ["Temizlik ve bakım"]);
        await Is(3, "Telefon açılmıyor, yazılım hatası", 22, Asama.Teslim, _tek1, "Yazılım", [], ["Yazılım yükleme", "Veri aktarımı"]);
        await Is(1, "Ekran lekeli", 12, Asama.Teslim, _tek2, Ekran, ["Galaxy A54 ekran paneli"], ["İşçilik"], kapora: 1000m);
        // Önceki iş emri bağlantısı (I6): aynı cihazın tekrar gelmesi, garanti kapsamında
        await Is(0, "Ekran yine titriyor (önceki onarım)", 6, Asama.Onarimda, _tek1, Ekran, ekranIphone, [], onceki: e1);

        // Onarılamadı ve iptal (muayene ücretli)
        await Is(4, "Sıvı teması, anakart yanık", 35, Asama.Onarilamadi, _tek2, "Sıvı teması", [], [], muayene: 150m);
        await Is(5, "Açılmıyor", 18, Asama.Iptal, _tek1, null, [], [], muayene: 100m);
        await Is(6, "Hoparlör sesi kısık", 9, Asama.Iptal, _tek2, null, [], []);

        // Açık iş emirleri: her durum
        await Is(7, "Kamera bulanık", 1, Asama.Beklemede, _tek1, null, [], []);
        await Is(8, "Şarj olmuyor, sallanınca bağlanıyor", 1, Asama.Beklemede, _tek1, "Şarj soketi", [], []);
        await Is(9, "Ekran kırık", 2, Asama.Atandi, _tek2, Ekran, [], [], aks: "Şarj aleti");
        await Is(10, "Laptop açılmıyor", 3, Asama.Incelemede, _tek1, "Anakart", [], []);
        await Is(2, "Ekran çatlak, görüntü gidip geliyor", 4, Asama.OnayBekliyor, _tek2, Ekran, [], ["İşçilik"], tahmin: 2650m, kapora: 500m);
        await Is(3, "Batarya yüzde 20'de kapanıyor", 5, Asama.Onarimda, _tek1, Batarya, ["Telefon bataryası (uyumlu)"], ["İşçilik"]);
        await Is(4, "Anakart onarımı için parça bekleniyor", 8, Asama.ParcaBekliyor, _tek2, "Anakart", [], [], tahmin: 3050m, kapora: 1000m);
        await Is(5, "Ekran değişimi tamamlandı", 3, Asama.Hazir, _tek1, Ekran, ekranIphone, ["İşçilik"], kapora: 1000m);
        await Is(6, "Şarj soketi değişti, teslime hazır", 2, Asama.Hazir, _tek2, "Şarj soketi", ["Şarj soketi kartı"], ["İşçilik"], kapora: 100m);
        await Is(7, "Batarya şişmesi", 14, Asama.Hazir, _tek1, Batarya, ["Telefon bataryası (uyumlu)"], ["İşçilik"]);

        // Sayım farkı: iki parça kritik stoğa düşer (demoda "kritik stok" süzgeci ve kırmızı satır görünsün)
        await _katalog.StokDuzeltmesiAsync(_parca["Telefon bataryası (uyumlu)"], -2, yon, "sayım farkı");
        await _katalog.StokDuzeltmesiAsync(_parca["iPhone 13 ekran paneli"], -1, yon, "sayım farkı");
    }

    private async Task<int> Is(
        int cihazSirasi, string ariza, double gunOnce, Asama son, Oturum tek, string? kategori, string[] parcalar, string[] hizmetler,
        decimal muayene = 0m, decimal kapora = 0m, decimal tahmin = 0m, string? aks = null, string? ondurum = null, int? onceki = null)
    {
        zaman.Simdi = _simdi.AddDays(-gunOnce);
        var id = (await _acma.AcAsync(
            new IsEmriAcmaIstegi(_cihazlar[cihazSirasi], ariza, true, true, muayene, muayene > 0, aks, ondurum, onceki), _resp)).IsEmri.Id;
        _isEmriSayisi++;
        if (kategori is not null && _kategori.TryGetValue(kategori, out var kid))
        {
            await AiVeKategoriAsync(id, kid, son);
        }

        if (son == Asama.Beklemede)
        {
            return id;
        }

        Ileri(1);
        await _islem.TeknisyenAtaAsync(id, tek.KullaniciId, _resp);
        if (son == Asama.Atandi)
        {
            return id;
        }

        if (son == Asama.Iptal)
        {
            Ileri(2);
            await Durum(id, IsEmriDurumu.Iptal, _resp);
            await TeslimAsync(id);
            return id;
        }

        Ileri(3);
        await Durum(id, IsEmriDurumu.Incelemede, tek);
        if (son == Asama.Incelemede)
        {
            return id;
        }

        Ileri(6);
        await _islem.ArizaTespitiGirAsync(id, TespitMetni(ariza), tahmin > 0 ? tahmin : 1500m, tek);
        if (son == Asama.Onarilamadi)
        {
            Ileri(5);
            await Durum(id, IsEmriDurumu.Onarilamadi, tek);
            Ileri(24);
            await TeslimAsync(id);
            return id;
        }

        Ileri(2);
        await Durum(id, IsEmriDurumu.OnayBekliyor, tek);
        if (kapora > 0)
        {
            Ileri(1);
            await _odeme.OdemeEkleAsync(id, OdemeTuru.Kapora, OdemeYontemi.Nakit, kapora, _resp);
        }

        if (son == Asama.OnayBekliyor)
        {
            return id;
        }

        Ileri(12);
        await Durum(id, IsEmriDurumu.Onarimda, _resp);
        foreach (var p in parcalar)
        {
            Ileri(4);
            await _parcaIslem.ParcaEkleAsync(id, _parca[p], 1, tek);
        }

        foreach (var h in hizmetler)
        {
            Ileri(1);
            await _hizmetIslem.HizmetEkleAsync(id, _hizmet[h], tek);
        }

        if (son == Asama.Onarimda)
        {
            return id;
        }

        Ileri(8);
        if (son == Asama.ParcaBekliyor)
        {
            await Durum(id, IsEmriDurumu.ParcaBekliyor, tek);
            return id;
        }

        await Durum(id, IsEmriDurumu.Hazir, tek);
        if (son == Asama.Hazir)
        {
            return id;
        }

        Ileri(20);
        await TeslimAsync(id);
        return id;
    }

    private async Task TeslimAsync(int id)
    {
        var detay = await _sorgu.DetayAsync(id, yon);
        if (detay.Bakiye > 0)
        {
            Ileri(1);
            await _odeme.OdemeEkleAsync(id, OdemeTuru.Nihai, id % 2 == 0 ? OdemeYontemi.Kart : OdemeYontemi.Nakit, detay.Bakiye, _resp);
        }

        Ileri(1);
        await Durum(id, IsEmriDurumu.TeslimEdildi, _resp);
    }

    private Task Durum(int id, IsEmriDurumu hedef, Oturum yapan) =>
        _islem.DurumDegistirAsync(new DurumDegistirmeIstegi(id, hedef), yapan);

    private void Ileri(double saat) => zaman.Simdi = zaman.Simdi.AddHours(saat);

    /// <summary>Gerçek yapay zekâ çağrısı yapılmaz; öneri ve onay doğrudan kayda yazılır (demoda "AI önerdi, kullanıcı onayladı" görünümü için).</summary>
    private async Task AiVeKategoriAsync(int isEmriId, int kategoriId, Asama son)
    {
        await using var baglam = await _fabrika.CreateDbContextAsync();
        var ie = await baglam.IsEmirleri.SingleAsync(i => i.Id == isEmriId);
        ie.AiSonucuKaydet(AiSonucDurumu.Onerildi, kategoriId);
        if (son != Asama.Beklemede && son != Asama.Atandi)
        {
            ie.OnayliKategoriBelirle(kategoriId);
        }

        await baglam.SaveChangesAsync();
    }

    private static string TespitMetni(string ariza) => $"İnceleme sonucu: {ariza.ToLowerInvariant()} doğrulandı.";

    private async Task OzetYazAsync()
    {
        var liste = (await _sorgu.ListeleAsync(new IsEmriListeIstegi(SayfaBoyutu: 200))).Satirlar;
        Console.WriteLine($"İş emri: {_isEmriSayisi}");
        foreach (var g in liste.GroupBy(s => s.Durum).OrderBy(g => g.Key))
        {
            Console.WriteLine($"  {g.Key}: {g.Count()}");
        }

        Console.WriteLine($"Demo parolası (yalnızca demo hesaplar): {demoParola}");
    }

    /// <summary>Luhn kontrol hanesi doğru, uydurma IMEI.</summary>
    private static string GecerliImei(int sira)
    {
        var govde = "35693803" + sira.ToString("D6");
        var toplam = 0;
        for (var i = 0; i < govde.Length; i++)
        {
            var hane = govde[govde.Length - 1 - i] - '0';
            if (i % 2 == 0)
            {
                hane *= 2;
                if (hane > 9)
                {
                    hane -= 9;
                }
            }

            toplam += hane;
        }

        return govde + ((10 - (toplam % 10)) % 10);
    }
}
