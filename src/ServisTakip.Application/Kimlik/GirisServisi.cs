using ServisTakip.Domain.Normalizasyon;

namespace ServisTakip.Application.Kimlik;

/// <summary>Kullanıcı girişi (K1, K4). Kullanıcı adı var mı yok mu bilgisi sızdırılmaz.</summary>
public sealed class GirisServisi(IKullaniciDeposu depo, IParolaOzetleyici ozetleyici)
{
    public const string GenelHataMesaji = "Kullanıcı adı veya parola hatalı.";
    public const string PasifHesapMesaji = "Bu hesap pasif durumda. Lütfen yöneticiye başvurun.";

    // Bilinmeyen kullanıcıda da doğrulama çalışsın diye kullanılan geçersiz özet (süre farkını azaltır).
    private const string SahteOzet = "$2a$12$000000000000000000000uJ0n0n0n0n0n0n0n0n0n0n0n0n0n0n0";

    public async Task<GirisSonucu> GirisYapAsync(string? kullaniciAdi, string? parola, CancellationToken ct = default)
    {
        var ad = Normalizer.KullaniciAdi(kullaniciAdi);
        if (ad.Length == 0 || string.IsNullOrEmpty(parola))
        {
            return GirisSonucu.Hata(GenelHataMesaji);
        }

        var kullanici = await depo.KullaniciAdiylaBulAsync(ad, ct);
        if (kullanici is null)
        {
            ozetleyici.Dogrula(parola, SahteOzet);
            return GirisSonucu.Hata(GenelHataMesaji);
        }

        if (!ozetleyici.Dogrula(parola, kullanici.ParolaHash))
        {
            return GirisSonucu.Hata(GenelHataMesaji);
        }

        return kullanici.Aktif
            ? GirisSonucu.Basari(new Oturum(kullanici.Id, kullanici.KullaniciAdi, kullanici.AdSoyad, kullanici.Rol))
            : GirisSonucu.Hata(PasifHesapMesaji);
    }
}
