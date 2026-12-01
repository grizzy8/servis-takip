using ServisTakip.Domain.Normalizasyon;

namespace ServisTakip.Application.Musteriler;

/// <summary>
/// Arama kutusuna yazılanın çözümlenmiş hâli (M1, M3). Harf yoksa telefon, varsa ad araması sayılır;
/// değer, veritabanındaki normalize alanla (<c>TelefonNorm</c>, <c>AramaAdi</c>) aynı biçime getirilir.
/// </summary>
public sealed record MusteriAramaSorgusu(MusteriAramaTuru Tur, string Deger)
{
    public static MusteriAramaSorgusu Olustur(string? girdi)
    {
        var temiz = girdi?.Trim();
        if (string.IsNullOrEmpty(temiz))
        {
            return Hepsi;
        }

        if (!temiz.Any(char.IsLetter))
        {
            // Kısmi numara aranabildiği için baştaki 0 atılır ("0532" -> "532").
            var rakamlar = Normalizer.Telefon(temiz).TrimStart('0');
            return rakamlar.Length == 0 ? Hepsi : new MusteriAramaSorgusu(MusteriAramaTuru.Telefon, rakamlar);
        }

        return new MusteriAramaSorgusu(MusteriAramaTuru.Ad, Normalizer.AramaAdi(temiz));
    }

    private static MusteriAramaSorgusu Hepsi { get; } = new(MusteriAramaTuru.Hepsi, string.Empty);
}
