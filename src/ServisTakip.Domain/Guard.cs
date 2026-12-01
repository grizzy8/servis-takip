namespace ServisTakip.Domain;

/// <summary>Varlık yapıcılarında ve metotlarında ortak doğrulamalar.</summary>
internal static class Guard
{
    public static string DoluMetin(string? deger, string alanAdi)
    {
        var temiz = deger?.Trim();
        return string.IsNullOrEmpty(temiz)
            ? throw new DomainKuraliException($"{alanAdi} boş olamaz.")
            : temiz;
    }

    public static string? IsteBagliMetin(string? deger)
    {
        var temiz = deger?.Trim();
        return string.IsNullOrEmpty(temiz) ? null : temiz;
    }

    public static decimal NegatifOlmayan(decimal deger, string alanAdi) =>
        deger < 0
            ? throw new DomainKuraliException($"{alanAdi} negatif olamaz.")
            : deger;

    public static int NegatifOlmayan(int deger, string alanAdi) =>
        deger < 0
            ? throw new DomainKuraliException($"{alanAdi} negatif olamaz.")
            : deger;

    /// <summary>Tarih-saatler UTC saklanır (Npgsql yerel saatli yazmayı reddeder).</summary>
    public static DateTime Utc(DateTime deger, string alanAdi) =>
        deger.Kind != DateTimeKind.Utc
            ? throw new DomainKuraliException($"{alanAdi} UTC olmalıdır.")
            : deger;
}
