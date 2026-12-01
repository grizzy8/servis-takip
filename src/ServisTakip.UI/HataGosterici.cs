using Serilog;
using ServisTakip.Application.Hatalar;

namespace ServisTakip.UI;

/// <summary>
/// Formlardaki try/catch bloklarının ve genel yakalayıcıların ortak çıkışı (G1, G2): ayrıntı günlüğe yazılır,
/// kullanıcıya yalnızca sade mesaj gösterilir.
/// </summary>
internal static class HataGosterici
{
    private const string Baslik = "Servis Takip";

    public static void Isle(Exception hata, IWin32Window? sahip = null)
    {
        var sonuc = HataCevirici.Cevir(hata);

        if (sonuc.GunlukDuzeyi == GunlukDuzeyi.Hata)
        {
            Log.Error(hata, "Beklenmeyen hata");
        }
        else
        {
            Log.Warning(hata, "Kullanıcıya bildirilen durum: {Mesaj}", sonuc.KullaniciMesaji);
        }

        var simge = sonuc.GunlukDuzeyi == GunlukDuzeyi.Hata ? MessageBoxIcon.Error : MessageBoxIcon.Warning;
        MessageBox.Show(sahip, sonuc.KullaniciMesaji, Baslik, MessageBoxButtons.OK, simge);
    }
}
