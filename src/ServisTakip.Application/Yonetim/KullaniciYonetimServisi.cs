using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Yonetim;

/// <summary>
/// Kullanıcı ekleme, rol değiştirme, pasifleştirme ve parola sıfırlama; yalnızca Yönetici (K3). Açık iş emri olan
/// teknisyen pasifleştirilemez ve teknisyen rolünden çıkarılamaz; son aktif Yönetici korunur.
/// </summary>
public sealed class KullaniciYonetimServisi(
    IKullaniciYonetimDeposu depo, IAcikIsEmriSorgusu acikIsEmirleri, IParolaOzetleyici ozetleyici)
{
    private const string Islem = "Kullanıcı yönetimi";

    public async Task<IReadOnlyList<Kullanici>> ListeleAsync(Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        return await depo.ListAsync(ct);
    }

    /// <summary>
    /// Atama ve liste filtresi için aktif teknisyenler (I2, I4). Tüm kullanıcıları listeleyen <see cref="ListeleAsync"/>
    /// yalnızca Yönetici'ye açıktır; Resepsiyon yalnızca teknisyen adlarını görür.
    /// </summary>
    public async Task<IReadOnlyList<Kullanici>> AktifTeknisyenlerAsync(Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.ResepsiyonVeyaYonetici(yapan, "Teknisyen listesini görme");
        var hepsi = await depo.ListAsync(ct);
        return [.. hepsi.Where(k => k.Aktif && k.Rol == Rol.Teknisyen).OrderBy(k => k.AdSoyad, StringComparer.CurrentCulture)];
    }

    public async Task<Kullanici> EkleAsync(
        string kullaniciAdi, string parola, string adSoyad, Rol rol, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        if (ParolaKurali.Dogrula(parola) is { } parolaHatasi)
        {
            throw new DomainKuraliException(parolaHatasi);
        }

        // Kurucu kullanıcı adını doğrular ve küçük harfe çevirir; özet yalnızca geçerli girdide hesaplanır.
        var kullanici = new Kullanici(kullaniciAdi, ozetleyici.Ozetle(parola), adSoyad, rol);
        if (await depo.KullaniciAdiVarMiAsync(kullanici.KullaniciAdi, ct))
        {
            throw new DomainKuraliException("Bu kullanıcı adı zaten kullanılıyor.");
        }

        return await depo.AddAsync(kullanici, ct);
    }

    public async Task RolDegistirAsync(int kullaniciId, Rol yeniRol, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        var kullanici = await BulAsync(kullaniciId, ct);

        if (kullanici.Rol != yeniRol)
        {
            if (kullanici.Rol == Rol.Teknisyen)
            {
                await AcikIsEmriYoksaAsync(kullanici, "rolü değiştirilemez", ct);
            }

            if (kullanici.Rol == Rol.Yonetici && kullanici.Aktif)
            {
                await SonYoneticiDegilseAsync(ct);
            }
        }

        kullanici.RolDegistir(yeniRol);
        await depo.UpdateAsync(kullanici, ct);
    }

    public async Task PasiflestirAsync(int kullaniciId, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        var kullanici = await BulAsync(kullaniciId, ct);

        if (kullanici.Id == yapan.KullaniciId)
        {
            throw new DomainKuraliException("Yönetici kendi hesabını pasifleştiremez.");
        }

        if (kullanici.Rol == Rol.Teknisyen)
        {
            await AcikIsEmriYoksaAsync(kullanici, "pasifleştirilemez", ct);
        }

        if (kullanici.Rol == Rol.Yonetici && kullanici.Aktif)
        {
            await SonYoneticiDegilseAsync(ct);
        }

        kullanici.Pasiflestir();
        await depo.UpdateAsync(kullanici, ct);
    }

    public async Task AktiflestirAsync(int kullaniciId, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        var kullanici = await BulAsync(kullaniciId, ct);

        kullanici.Aktiflestir();
        await depo.UpdateAsync(kullanici, ct);
    }

    public async Task ParolaSifirlaAsync(int kullaniciId, string yeniParola, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        if (ParolaKurali.Dogrula(yeniParola) is { } hata)
        {
            throw new DomainKuraliException(hata);
        }

        var kullanici = await BulAsync(kullaniciId, ct);
        kullanici.ParolaHashDegistir(ozetleyici.Ozetle(yeniParola));
        await depo.UpdateAsync(kullanici, ct);
    }

    private async Task<Kullanici> BulAsync(int id, CancellationToken ct) =>
        await depo.GetByIdAsync(id, ct) ?? throw new DomainKuraliException("Kullanıcı bulunamadı.");

    private async Task AcikIsEmriYoksaAsync(Kullanici kullanici, string sonuc, CancellationToken ct)
    {
        var sayi = await acikIsEmirleri.TeknisyeninAsync(kullanici.Id, ct);
        if (sayi > 0)
        {
            throw new DomainKuraliException(
                $"Teknisyenin {sayi} açık iş emri var; {sonuc}. Önce iş emirlerini yeniden atayın ya da kapatın.");
        }
    }

    private async Task SonYoneticiDegilseAsync(CancellationToken ct)
    {
        if (await depo.AktifYoneticiSayisiAsync(ct) <= 1)
        {
            throw new DomainKuraliException("Bu işlem son aktif Yönetici'yi etkiler; önce başka bir Yönetici tanımlayın.");
        }
    }
}
