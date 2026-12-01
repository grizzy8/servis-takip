namespace ServisTakip.Domain;

/// <summary>Varlık yapıcılarında ve metotlarında ortak doğrulamalar.</summary>
internal static class Guard
{
    /// <summary>Boş olamayan metin; kırpılmış uzunluğu <paramref name="enCok"/>'u aşamaz (<see cref="AlanSinirlari"/>).</summary>
    public static string DoluMetin(string? deger, string alanAdi, int enCok)
    {
        var temiz = deger?.Trim();
        return string.IsNullOrEmpty(temiz)
            ? throw new DomainKuraliException($"{alanAdi} boş olamaz.")
            : EnCok(temiz, alanAdi, enCok)!;
    }

    /// <summary>İsteğe bağlı metin (boşsa null); kırpılmış uzunluğu <paramref name="enCok"/>'u aşamaz.</summary>
    public static string? IsteBagliMetin(string? deger, string alanAdi, int enCok)
    {
        var temiz = deger?.Trim();
        return string.IsNullOrEmpty(temiz) ? null : EnCok(temiz, alanAdi, enCok);
    }

    /// <summary>
    /// Zaten normalize edilmiş bir değerin (IMEI, seri no, kullanıcı adı) uzunluk sınırı. Aşım, veritabanına
    /// yazılırken <c>DbUpdateException</c> olarak değil anlaşılır bir kural hatası olarak döner.
    /// </summary>
    public static string? EnCok(string? deger, string alanAdi, int enCok) =>
        deger is not null && deger.Length > enCok
            ? throw new DomainKuraliException($"{alanAdi} en çok {enCok} karakter olabilir.")
            : deger;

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
