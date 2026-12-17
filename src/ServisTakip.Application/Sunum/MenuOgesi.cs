namespace ServisTakip.Application.Sunum;

/// <param name="Kod">Sayfanın kararlı adı; ekran bu koda göre içerik üretir.</param>
/// <param name="Baslik">Menüde görünen Türkçe başlık.</param>
public sealed record MenuOgesi(string Kod, string Baslik);
