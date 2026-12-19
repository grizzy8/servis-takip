using System.Globalization;
using System.Text;

namespace ServisTakip.Domain.Normalizasyon;

/// <summary>
/// Kayıttan önce uygulanan normalizasyon kuralları (docs/veri-modeli.md §8).
/// Collation ya da ILIKE'a güvenilmez; her kural burada, tek yerde durur.
/// </summary>
public static class Normalizer
{
    private const string UlkeKodu = "90";
    private const string UlusalOnek = "0";
    private const string UluslararasiOnek = "00";
    private const int UlkeKodluUzunluk = 12;
    private const int UlusalUzunluk = 11;

    /// <summary>Rakam dışını atar; "00", "90" ve "0" öneklerini kurala göre temizler. Rakam yoksa boş döner.</summary>
    public static string Telefon(string? girdi)
    {
        var rakamlar = SadeceRakam(girdi);

        if (rakamlar.StartsWith(UluslararasiOnek, StringComparison.Ordinal))
        {
            rakamlar = rakamlar[UluslararasiOnek.Length..];
        }

        if (rakamlar.Length == UlkeKodluUzunluk && rakamlar.StartsWith(UlkeKodu, StringComparison.Ordinal))
        {
            return rakamlar[UlkeKodu.Length..];
        }

        // "+90 0532 ..." gibi ülke kodundan sonra ulusal "0" önekinin de yazıldığı biçim.
        if (rakamlar.Length == UlkeKodluUzunluk + UlusalOnek.Length
            && rakamlar.StartsWith(UlkeKodu + UlusalOnek, StringComparison.Ordinal))
        {
            return rakamlar[(UlkeKodu.Length + UlusalOnek.Length)..];
        }

        if (rakamlar.Length == UlusalUzunluk && rakamlar.StartsWith(UlusalOnek, StringComparison.Ordinal))
        {
            return rakamlar[UlusalOnek.Length..];
        }

        return rakamlar;
    }

    /// <summary>Yalnızca rakam saklanır; rakam yoksa null (alan isteğe bağlı).</summary>
    public static string? Imei(string? girdi)
    {
        var rakamlar = SadeceRakam(girdi);
        return rakamlar.Length == 0 ? null : rakamlar;
    }

    /// <summary>Trim + büyük harf; boşsa null (alan isteğe bağlı).</summary>
    public static string? SeriNo(string? girdi)
    {
        var temiz = girdi?.Trim();
        return string.IsNullOrEmpty(temiz) ? null : temiz.ToUpperInvariant();
    }

    /// <summary>
    /// Türkçe-duyarsız arama biçimi: küçük harf, İ/I/ı → i, ş→s, ğ→g, ü→u, ö→o, ç→c; â, î, û gibi şapkalı harfler
    /// de sade harfe iner. Metin önce ayrıştırılır (FormD) ve birleşik işaretler atılır; böylece "Hâlil" ile "Halil",
    /// ayrıştırılmış "İ" (I + nokta) ile "İ" aynı sonucu verir. Kültür ayarına bağlı değildir.
    /// </summary>
    public static string AramaAdi(string? girdi)
    {
        var temiz = girdi?.Trim();
        if (string.IsNullOrEmpty(temiz))
        {
            return string.Empty;
        }

        string ayrik;
        try
        {
            ayrik = temiz.Normalize(NormalizationForm.FormD);
        }
        catch (ArgumentException)
        {
            throw new DomainKuraliException("Metin geçersiz karakter içeriyor.");
        }

        var sonuc = new StringBuilder(ayrik.Length);
        foreach (var harf in ayrik)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(harf) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            sonuc.Append(harf == 'ı' ? 'i' : char.ToLowerInvariant(harf));
        }

        return sonuc.ToString();
    }

    /// <summary>Trim + küçük harf. Karakter kümesi doğrulaması Kullanici varlığında yapılır.</summary>
    public static string KullaniciAdi(string? girdi) =>
        (girdi ?? string.Empty).Trim().ToLowerInvariant();

    private static string SadeceRakam(string? girdi) =>
        string.IsNullOrEmpty(girdi) ? string.Empty : new string(girdi.Where(char.IsAsciiDigit).ToArray());
}
