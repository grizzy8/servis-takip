using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Sunum;

public sealed record KullaniciYonetimSatiri(int Id, string KullaniciAdi, string AdSoyad, string Rol, bool Aktif);

public interface IKullaniciSayfasiGorunumu : IYonetimGorunumu
{
    void KullanicilariGoster(IReadOnlyList<KullaniciYonetimSatiri> satirlar, int? seciliId);
}

/// <summary>
/// Kullanıcı yönetimi (K3): ekleme, rol değiştirme, parola sıfırlama, pasifleştirme. Kurallar (açık iş emri olan teknisyen,
/// son yönetici, kendi hesabı) <see cref="KullaniciYonetimServisi"/>'ndedir ve mesajları olduğu gibi gösterilir.
/// Parola hiçbir zaman listeye ya da iletiye yazılmaz. Yeni kullanıcı alan sırası: ad soyad, kullanıcı adı, parola, rol.
/// </summary>
public sealed class KullaniciSayfasiPresenter(
    IKullaniciSayfasiGorunumu gorunum, KullaniciYonetimServisi kullanicilar, Oturum oturum, Action<Exception>? gunluk = null)
    : YonetimPresenterTaban(gorunum, gunluk)
{
    private static readonly Rol[] Roller = [Rol.Resepsiyon, Rol.Teknisyen, Rol.Yonetici];
    private static readonly string[] RolAdlari = [.. Roller.Select(Gosterim.RolAdi)];

    private IReadOnlyList<KullaniciYonetimSatiri> _tumu = [];

    public Task YukleAsync(int? seciliId = null, CancellationToken ct = default) =>
        YukleKoruluAsync(
            () => kullanicilar.ListeleAsync(oturum, ct),
            liste =>
            {
                _tumu = [.. liste.OrderBy(k => k.KullaniciAdi, StringComparer.Ordinal)
                    .Select(k => new KullaniciYonetimSatiri(k.Id, k.KullaniciAdi, k.AdSoyad, Gosterim.RolAdi(k.Rol), k.Aktif))];
                var pasifler = gorunum.PasifleriGoster;
                gorunum.KullanicilariGoster([.. _tumu.Where(k => pasifler || k.Aktif)], seciliId);
            });

    public Task YeniKullaniciAsync(CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        AlanTanimi[] alanlar =
        [
            new("Ad soyad", AlanTuru.Metin, string.Empty),
            new("Kullanıcı adı (küçük harf, rakam, . ve _)", AlanTuru.Metin, string.Empty),
            new("Parola (en az 8 karakter)", AlanTuru.Parola, string.Empty),
            new("Rol", AlanTuru.Secim, Array.IndexOf(Roller, Rol.Teknisyen), RolAdlari),
        ];
        if (gorunum.GirdiIste("Yeni kullanıcı", alanlar) is not { } d)
        {
            return;
        }

        var kullanici = await kullanicilar.EkleAsync(Metin(d[1]), Metin(d[2]), Metin(d[0]), RolSec(d[3]), oturum, ct);
        await YukleAsync(kullanici.Id, ct);
    });

    public Task RolDegistirAsync(int kullaniciId, CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (Bul(kullaniciId) is not { } mevcut)
        {
            return;
        }

        AlanTanimi[] alanlar = [new($"Yeni rol — {mevcut.AdSoyad}", AlanTuru.Secim, Array.IndexOf(RolAdlari, mevcut.Rol), RolAdlari)];
        if (gorunum.GirdiIste("Rolü değiştir", alanlar) is not { } d)
        {
            return;
        }

        await kullanicilar.RolDegistirAsync(kullaniciId, RolSec(d[0]), oturum, ct);
        await YukleAsync(kullaniciId, ct);
    });

    public Task ParolaSifirlaAsync(int kullaniciId, CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (Bul(kullaniciId) is not { } mevcut)
        {
            return;
        }

        AlanTanimi[] alanlar = [new($"Yeni parola — {mevcut.AdSoyad} (en az 8 karakter)", AlanTuru.Parola, string.Empty)];
        if (gorunum.GirdiIste("Parolayı sıfırla", alanlar) is not { } d)
        {
            return;
        }

        await kullanicilar.ParolaSifirlaAsync(kullaniciId, Metin(d[0]), oturum, ct);
        await YukleAsync(kullaniciId, ct);
    });

    public Task DurumDegistirAsync(int kullaniciId, CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (Bul(kullaniciId) is not { } kullanici)
        {
            return;
        }

        if (kullanici.Aktif)
        {
            if (!gorunum.OnayIste($"{kullanici.AdSoyad} pasifleştirilsin mi? Bu kullanıcı artık giriş yapamaz; geçmiş kayıtlar korunur."))
            {
                return;
            }

            await kullanicilar.PasiflestirAsync(kullaniciId, oturum, ct);
        }
        else
        {
            await kullanicilar.AktiflestirAsync(kullaniciId, oturum, ct);
        }

        await YukleAsync(kullaniciId, ct);
    });

    private KullaniciYonetimSatiri? Bul(int id) => _tumu.FirstOrDefault(k => k.Id == id);

    private static Rol RolSec(object? sira) => Roller[Tamsayi(sira)];
}
