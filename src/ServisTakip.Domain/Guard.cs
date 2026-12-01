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

    /// <summary>
    /// Para tutarı: negatif olamaz, en çok 2 ondalık basamak içerir (veritabanı <c>numeric(12,2)</c> yuvarlamasın diye;
    /// yuvarlama bellekteki ve okunan değeri ayrıştırıp bakiye == 0 kontrolünü bozardı) ve üst sınırı aşamaz.
    /// </summary>
    public static decimal Para(decimal deger, string alanAdi)
    {
        if (deger < 0)
        {
            throw new DomainKuraliException($"{alanAdi} negatif olamaz.");
        }

        if (decimal.Round(deger, AlanSinirlari.ParaOndalikBasamak) != deger)
        {
            throw new DomainKuraliException($"{alanAdi} en çok {AlanSinirlari.ParaOndalikBasamak} ondalık basamak içerebilir.");
        }

        return deger > AlanSinirlari.EnCokPara
            ? throw new DomainKuraliException($"{alanAdi} en çok {AlanSinirlari.EnCokPara:0} ₺ olabilir.")
            : deger;
    }

    public static int NegatifOlmayan(int deger, string alanAdi) =>
        deger < 0
            ? throw new DomainKuraliException($"{alanAdi} negatif olamaz.")
            : deger;

    /// <summary>Enum değeri tanımlı olmalı; <c>(OdemeTuru)99</c> gibi dışarıdan gelen sayıları reddeder.</summary>
    public static TEnum TanimliDeger<TEnum>(TEnum deger, string alanAdi)
        where TEnum : struct, Enum =>
        Enum.IsDefined(deger)
            ? deger
            : throw new DomainKuraliException($"{alanAdi} geçersiz.");

    /// <summary>Garanti süresi (gün): negatif olamaz, <see cref="AlanSinirlari.EnCokGarantiGun"/>'u aşamaz.</summary>
    public static int GarantiGun(int deger, string alanAdi)
    {
        NegatifOlmayan(deger, alanAdi);
        return deger > AlanSinirlari.EnCokGarantiGun
            ? throw new DomainKuraliException($"{alanAdi} en çok {AlanSinirlari.EnCokGarantiGun} gün olabilir.")
            : deger;
    }

    /// <summary>Tarih-saatler UTC saklanır (Npgsql yerel saatli yazmayı reddeder).</summary>
    public static DateTime Utc(DateTime deger, string alanAdi) =>
        deger.Kind != DateTimeKind.Utc
            ? throw new DomainKuraliException($"{alanAdi} UTC olmalıdır.")
            : deger;
}
