using System.Collections.Concurrent;
using System.IO;
using System.Text;
using DevExpress.Utils.Svg;

namespace ServisTakip.UI.Ekranlar;

/// <summary>Gömülü SVG simgelerin renk varyantları.</summary>
public enum SimgeRengi
{
    /// <summary>Koyu gri çizgi, vurgu rengi ayrıntı.</summary>
    Varsayilan,
    /// <summary>Birincil (renkli) düğme üzerinde beyaz simge.</summary>
    Beyaz,
    /// <summary>Tehlikeli işlem (pasifleştirme) simgesi.</summary>
    Tehlike,
    /// <summary>Pasif / ipucu simgesi.</summary>
    Soluk,
}

/// <summary>
/// <c>Kaynaklar/Simgeler/*.svg</c> altındaki projeye özgü 24×24 simgeleri önbellekli yükler. Dosyalardaki iki renk
/// (<c>#334155</c> çizgi, <c>#4F46E5</c> vurgu) seçilen varyanta göre yeniden renklendirilir; böylece her simge tek dosyadır.
/// </summary>
public static class Simgeler
{
    private const string KaynakCizgi = "#334155";
    private const string KaynakVurgu = "#4F46E5";

    private static readonly ConcurrentDictionary<string, string?> Ham = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<(string Ad, SimgeRengi Renk), SvgImage?> Onbellek = new();

    public static SvgImage? Al(string ad, SimgeRengi renk = SimgeRengi.Varsayilan) =>
        string.IsNullOrWhiteSpace(ad) ? null : Onbellek.GetOrAdd((ad, renk), static k => Yukle(k.Ad, k.Renk));

    private static SvgImage? Yukle(string ad, SimgeRengi renk)
    {
        var ham = Ham.GetOrAdd(ad, static dosya =>
        {
            using var akim = typeof(Simgeler).Assembly.GetManifestResourceStream($"Simgeler.{dosya}.svg");
            if (akim is null)
            {
                return null;
            }

            using var okuyucu = new StreamReader(akim, Encoding.UTF8);
            return okuyucu.ReadToEnd();
        });

        if (ham is null)
        {
            return null;
        }

        var (cizgi, vurgu) = renk switch
        {
            SimgeRengi.Beyaz => ("#FFFFFF", "#CFE6EA"),
            SimgeRengi.Tehlike => ("#B42318", "#B42318"),
            SimgeRengi.Soluk => ("#8A8F98", "#B4B8BF"),
            _ => ("#3B3F46", TasarimSistemi.Hex(TasarimSistemi.Vurgu)),
        };

        var metin = ham
            .Replace(KaynakCizgi, cizgi, StringComparison.OrdinalIgnoreCase)
            .Replace(KaynakVurgu, vurgu, StringComparison.OrdinalIgnoreCase);
        using var bellek = new MemoryStream(Encoding.UTF8.GetBytes(metin));
        return SvgImage.FromStream(bellek);
    }
}
