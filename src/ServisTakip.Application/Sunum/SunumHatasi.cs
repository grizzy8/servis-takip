using ServisTakip.Application.Hatalar;

namespace ServisTakip.Application.Sunum;

/// <summary>
/// Presenter'ların ortak hata yolu: kullanıcıya <see cref="HataCevirici"/> mesajı verilir (iç ayrıntı sızmaz);
/// yalnızca beklenmeyen hatalar günlüğe gider, beklenen kural hataları (boş ad, aynı IMEI...) günlüğü doldurmaz.
/// </summary>
internal static class SunumHatasi
{
    public static string Mesajla(Exception hata, Action<Exception>? gunluk)
    {
        var sonuc = HataCevirici.Cevir(hata);
        if (sonuc.GunlukDuzeyi == GunlukDuzeyi.Hata)
        {
            gunluk?.Invoke(hata);
        }

        return sonuc.KullaniciMesaji;
    }
}
