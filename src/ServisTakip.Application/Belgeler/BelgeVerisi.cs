namespace ServisTakip.Application.Belgeler;

/// <summary>Belgedeki "etiket: değer" satırı.</summary>
public sealed record BelgeSatiri(string Etiket, string Deger);

public sealed record BelgeBolumu(string Baslik, IReadOnlyList<BelgeSatiri> Satirlar);

/// <summary>
/// Yazdırılabilir belgenin (kabul fişi, makbuz) çizimden bağımsız içeriği. İçerik burada üretilir ve test edilir;
/// arayüz yalnızca çizer. Tarihler Türkiye saatiyle, tutarlar metin olarak hazırdır.
/// </summary>
public sealed record BelgeVerisi(
    string Baslik,
    string BelgeNo,
    string Tarih,
    IReadOnlyList<BelgeBolumu> Bolumler,
    IReadOnlyList<string> Notlar,
    IReadOnlyList<string> ImzaAlanlari);
