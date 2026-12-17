using ServisTakip.Domain.Durumlar;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.IsEmirleri;

/// <param name="YoneticiMudahalesi">Tanımlı olmayan geçiş: yalnızca Yönetici, neden girerek yapabilir (D3).</param>
public sealed record GecisSecenegi(IsEmriDurumu Hedef, bool YoneticiMudahalesi);

/// <summary>
/// Bir rolün, bir durumdan hangi durumlara geçebileceği. Kural tek yerde, durum sınıflarındadır (durum deseni);
/// ekran seçenekleri buradan alır, kuralı kendisi tekrar yazmaz.
/// </summary>
public static class IsEmriGecisleri
{
    /// <summary>Tanımlı geçişler önce, Yönetici'ye özel müdahale geçişleri sonra gelir.</summary>
    public static IReadOnlyList<GecisSecenegi> Hedefler(IsEmriDurumu mevcut, Rol rol)
    {
        var durum = IsEmriDurum.Olustur(mevcut);
        var adaylar = Enum.GetValues<IsEmriDurumu>()
            .Where(hedef => hedef != mevcut)
            .Select(hedef => (Hedef: hedef, Karar: durum.Karar(hedef, rol)))
            .ToList();

        return
        [
            .. adaylar.Where(a => a.Karar == GecisKarari.Izinli).Select(a => new GecisSecenegi(a.Hedef, false)),
            .. adaylar.Where(a => a.Karar == GecisKarari.YoneticiMudahalesiGerekli).Select(a => new GecisSecenegi(a.Hedef, true)),
        ];
    }
}
