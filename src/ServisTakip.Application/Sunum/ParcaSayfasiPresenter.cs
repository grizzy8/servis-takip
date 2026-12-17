using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Yonetim;

namespace ServisTakip.Application.Sunum;

/// <summary>Parça listesindeki satır. <see cref="Kritik"/> yalnızca aktif parça için geçerlidir (P5).</summary>
public sealed record ParcaYonetimSatiri(
    int Id, string Ad, string Tur, string UyumluNot, int Stok, int KritikEsik, decimal BirimFiyat, int GarantiGun, bool Aktif)
{
    public bool Kritik => Aktif && Stok <= KritikEsik;
}

public interface IParcaSayfasiGorunumu : IYonetimGorunumu
{
    bool SadeceKritik { get; }

    /// <summary>Listeyi yeniler; <paramref name="seciliId"/> listedeyse seçer. Bu çağrıdan doğan seçim olayları yok sayılmalıdır.</summary>
    void ParcalariGoster(IReadOnlyList<ParcaYonetimSatiri> satirlar, int? seciliId);
}

/// <summary>
/// Parça ve stok yönetimi (P1-P6): kart ekleme/düzenleme, stok girişi/düzeltme (stok kartta salt okunur, yalnızca hareketle
/// değişir), pasifleştirme. Yetki ve kurallar <see cref="KatalogServisi"/>'ndedir; Yönetici dışı kullanıcı servis mesajını görür.
/// Girdi penceresi alan sırası: kart = ad, tür, uyumlu model notu, birim fiyat, kritik stok eşiği, varsayılan garanti (gün);
/// stok = miktar (ya da fark), not.
/// </summary>
public sealed class ParcaSayfasiPresenter(
    IParcaSayfasiGorunumu gorunum, KatalogServisi katalog, Oturum oturum, Action<Exception>? gunluk = null)
    : YonetimPresenterTaban(gorunum, gunluk)
{
    private const int VarsayilanEsik = 2;
    private const int VarsayilanGarantiGun = 90;

    private IReadOnlyList<ParcaYonetimSatiri> _tumu = [];

    public Task YukleAsync(int? seciliId = null, CancellationToken ct = default) =>
        YukleKoruluAsync(
            () => katalog.ParcalariListeleAsync(oturum, ct),
            parcalar =>
            {
                _tumu = [.. parcalar.Select(p => new ParcaYonetimSatiri(
                    p.Id, p.Ad, p.ParcaTuru, p.UyumluModelNotu ?? string.Empty, p.StokMiktari, p.KritikStokEsigi,
                    p.BirimFiyat, p.VarsayilanGarantiGun, p.Aktif))];
                var pasifler = gorunum.PasifleriGoster;
                var kritik = gorunum.SadeceKritik;
                gorunum.ParcalariGoster([.. _tumu.Where(p => (pasifler || p.Aktif) && (!kritik || p.Kritik))], seciliId);
            });

    public Task YeniParcaAsync(CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        var turler = await katalog.ParcaTurleriAsync(oturum, ct);
        if (turler.Count == 0)
        {
            gorunum.HataGoster("Tanımlı parça türü yok.");
            return;
        }

        if (gorunum.GirdiIste("Yeni parça", KartAlanlari(turler, null)) is not { } d)
        {
            return;
        }

        var parca = await katalog.ParcaEkleAsync(
            Metin(d[0]), TurSec(turler, d[1]), Ondalik(d[3]), Tamsayi(d[4]), Tamsayi(d[5]), oturum, BosIseNull(d[2]), ct);
        await YukleAsync(parca.Id, ct);
    });

    public Task ParcaDuzenleAsync(int parcaId, CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (Bul(parcaId) is not { } mevcut)
        {
            return;
        }

        var turler = await katalog.ParcaTurleriAsync(oturum, ct);
        if (gorunum.GirdiIste($"Parçayı düzenle — {mevcut.Ad}", KartAlanlari(turler, mevcut)) is not { } d)
        {
            return;
        }

        await katalog.ParcaGuncelleAsync(
            parcaId, Metin(d[0]), TurSec(turler, d[1]), BosIseNull(d[2]), Ondalik(d[3]), Tamsayi(d[4]), Tamsayi(d[5]), oturum, ct);
        await YukleAsync(parcaId, ct);
    });

    public Task StokGirisiAsync(int parcaId, CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (Bul(parcaId) is not { } parca ||
            gorunum.GirdiIste($"Stok girişi — {parca.Ad}", StokAlanlari("Giriş miktarı", 1)) is not { } d)
        {
            return;
        }

        await katalog.StokGirisiAsync(parcaId, Tamsayi(d[0]), oturum, BosIseNull(d[1]), ct);
        await YukleAsync(parcaId, ct);
    });

    /// <summary>Sayım farkı: artı değer stoğu artırır, eksi değer azaltır; stok sıfırın altına düşemez.</summary>
    public Task StokDuzeltmeAsync(int parcaId, CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (Bul(parcaId) is not { } parca ||
            gorunum.GirdiIste($"Stok düzeltmesi — {parca.Ad} (şu an {parca.Stok})", StokAlanlari("Fark (+/-)", 0)) is not { } d)
        {
            return;
        }

        await katalog.StokDuzeltmesiAsync(parcaId, Tamsayi(d[0]), oturum, BosIseNull(d[1]), ct);
        await YukleAsync(parcaId, ct);
    });

    public Task DurumDegistirAsync(int parcaId, CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (Bul(parcaId) is not { } parca)
        {
            return;
        }

        if (parca.Aktif)
        {
            if (!gorunum.OnayIste($"{parca.Ad} pasifleştirilsin mi? Geçmiş iş emirleri korunur; yeni iş emrinde seçilemez."))
            {
                return;
            }

            await katalog.ParcaPasiflestirAsync(parcaId, oturum, ct);
        }
        else
        {
            await katalog.ParcaAktiflestirAsync(parcaId, oturum, ct);
        }

        await YukleAsync(parcaId, ct);
    });

    private ParcaYonetimSatiri? Bul(int id) => _tumu.FirstOrDefault(p => p.Id == id);

    private static string TurSec(IReadOnlyList<string> turler, object? sira) =>
        sira is int i && i >= 0 && i < turler.Count ? turler[i] : string.Empty;

    private static AlanTanimi[] KartAlanlari(IReadOnlyList<string> turler, ParcaYonetimSatiri? mevcut)
    {
        var turSirasi = mevcut is null ? 0 : Math.Max(0, turler.ToList().FindIndex(t => string.Equals(t, mevcut.Tur, StringComparison.OrdinalIgnoreCase)));
        return
        [
            new("Ad", AlanTuru.Metin, mevcut?.Ad ?? string.Empty),
            new("Parça türü", AlanTuru.Secim, turSirasi, turler),
            new("Uyumlu marka/model notu", AlanTuru.Metin, mevcut?.UyumluNot ?? string.Empty),
            new("Birim fiyat (₺)", AlanTuru.Ondalik, mevcut?.BirimFiyat ?? 0m),
            new("Kritik stok eşiği", AlanTuru.Tamsayi, mevcut?.KritikEsik ?? VarsayilanEsik),
            new("Varsayılan garanti (gün)", AlanTuru.Tamsayi, mevcut?.GarantiGun ?? VarsayilanGarantiGun),
        ];
    }

    private static AlanTanimi[] StokAlanlari(string miktarEtiketi, int varsayilan) =>
    [
        new(miktarEtiketi, AlanTuru.Tamsayi, varsayilan),
        new("Not (isteğe bağlı)", AlanTuru.Metin, string.Empty),
    ];
}
