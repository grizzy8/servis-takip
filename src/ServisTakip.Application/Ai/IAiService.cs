namespace ServisTakip.Application.Ai;

/// <summary>
/// Yapay zekâ sağlayıcısı soyutlaması: bulut (Gemini) ya da yerel model değiştirilebilir. Sağlayıcı yalnızca ham JSON
/// metni döner; maskeleme, istem kurma ve çıktı doğrulama sağlayıcıdan bağımsızdır ve servis katmanında yapılır.
/// </summary>
public interface IAiService
{
    /// <summary>Anahtar/yapılandırma yoksa false; çağıran hiç istek göndermez (A5).</summary>
    bool Etkin { get; }

    /// <summary>
    /// İstek sağlayıcıya iletilir, modelin ürettiği JSON metni döner. Bağlantı, kimlik, kota ya da engelleme
    /// sorunlarında <see cref="AiHatasi"/> fırlatılır; başka istisna kod hatası sayılır.
    /// </summary>
    Task<string> JsonUretAsync(AiIstegi istek, CancellationToken ct = default);
}
