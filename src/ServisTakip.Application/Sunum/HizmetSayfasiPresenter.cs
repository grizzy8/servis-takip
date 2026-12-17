using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Yonetim;

namespace ServisTakip.Application.Sunum;

public sealed record HizmetYonetimSatiri(int Id, string Ad, decimal VarsayilanUcret, int GarantiGun, bool Aktif);

public interface IHizmetSayfasiGorunumu : IYonetimGorunumu
{
    void HizmetleriGoster(IReadOnlyList<HizmetYonetimSatiri> satirlar, int? seciliId);
}

/// <summary>
/// Hizmet kalemi yönetimi (H1, H3): ekleme, düzenleme, pasifleştirme. Girdi penceresi alan sırası: ad, varsayılan ücret,
/// varsayılan garanti (gün). Mevcut iş emri satırları anlık kayıttır; katalog değişikliği onları etkilemez (B3).
/// </summary>
public sealed class HizmetSayfasiPresenter(
    IHizmetSayfasiGorunumu gorunum, KatalogServisi katalog, Oturum oturum, Action<Exception>? gunluk = null)
    : YonetimPresenterTaban(gorunum, gunluk)
{
    private const int VarsayilanGarantiGun = 30;

    private IReadOnlyList<HizmetYonetimSatiri> _tumu = [];

    public Task YukleAsync(int? seciliId = null, CancellationToken ct = default) =>
        YukleKoruluAsync(
            () => katalog.HizmetleriListeleAsync(oturum, ct),
            hizmetler =>
            {
                _tumu = [.. hizmetler.Select(h => new HizmetYonetimSatiri(h.Id, h.Ad, h.VarsayilanUcret, h.VarsayilanGarantiGun, h.Aktif))];
                var pasifler = gorunum.PasifleriGoster;
                gorunum.HizmetleriGoster([.. _tumu.Where(h => pasifler || h.Aktif)], seciliId);
            });

    public Task YeniHizmetAsync(CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (gorunum.GirdiIste("Yeni hizmet kalemi", Alanlar(null)) is not { } d)
        {
            return;
        }

        var hizmet = await katalog.HizmetEkleAsync(Metin(d[0]), Ondalik(d[1]), Tamsayi(d[2]), oturum, ct);
        await YukleAsync(hizmet.Id, ct);
    });

    public Task HizmetDuzenleAsync(int hizmetId, CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (Bul(hizmetId) is not { } mevcut ||
            gorunum.GirdiIste($"Hizmeti düzenle — {mevcut.Ad}", Alanlar(mevcut)) is not { } d)
        {
            return;
        }

        await katalog.HizmetGuncelleAsync(hizmetId, Metin(d[0]), Ondalik(d[1]), Tamsayi(d[2]), oturum, ct);
        await YukleAsync(hizmetId, ct);
    });

    public Task DurumDegistirAsync(int hizmetId, CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (Bul(hizmetId) is not { } hizmet)
        {
            return;
        }

        if (hizmet.Aktif)
        {
            if (!gorunum.OnayIste($"{hizmet.Ad} pasifleştirilsin mi? Geçmiş iş emirleri korunur; yeni iş emrinde seçilemez."))
            {
                return;
            }

            await katalog.HizmetPasiflestirAsync(hizmetId, oturum, ct);
        }
        else
        {
            await katalog.HizmetAktiflestirAsync(hizmetId, oturum, ct);
        }

        await YukleAsync(hizmetId, ct);
    });

    private HizmetYonetimSatiri? Bul(int id) => _tumu.FirstOrDefault(h => h.Id == id);

    private static AlanTanimi[] Alanlar(HizmetYonetimSatiri? mevcut) =>
    [
        new("Ad", AlanTuru.Metin, mevcut?.Ad ?? string.Empty),
        new("Varsayılan ücret (₺)", AlanTuru.Ondalik, mevcut?.VarsayilanUcret ?? 0m),
        new("Varsayılan garanti (gün)", AlanTuru.Tamsayi, mevcut?.GarantiGun ?? VarsayilanGarantiGun),
    ];
}
