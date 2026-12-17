namespace ServisTakip.Application.Ai;

/// <summary>Sağlayıcıdan bağımsız istek. <paramref name="KullaniciMetni"/> maskelenmiş olmalıdır.</summary>
/// <param name="Talimat">Modelin rolü ve kuralları (sistem talimatı).</param>
/// <param name="KullaniciMetni">Modele veri olarak verilen, kişisel verisi maskelenmiş metin.</param>
/// <param name="IzinliDegerler">Modelin "kategori" alanı için seçebileceği tek geçerli değerler.</param>
public sealed record AiIstegi(string Talimat, string KullaniciMetni, IReadOnlyList<string> IzinliDegerler);
