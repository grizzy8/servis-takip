namespace ServisTakip.Application.Kimlik;

/// <summary>Parola uzunluk kuralı (K1). Karmaşıklık zorunlu değil; uzun parola cümleleri serbest.</summary>
public static class ParolaKurali
{
    public const int EnAzUzunluk = 8;

    /// <summary>Kural sağlanıyorsa null, değilse kullanıcıya gösterilecek mesaj.</summary>
    public static string? Dogrula(string? parola)
    {
        if (string.IsNullOrWhiteSpace(parola))
        {
            return "Parola boş olamaz.";
        }

        return parola.Length < EnAzUzunluk
            ? $"Parola en az {EnAzUzunluk} karakter olmalıdır."
            : null;
    }
}
