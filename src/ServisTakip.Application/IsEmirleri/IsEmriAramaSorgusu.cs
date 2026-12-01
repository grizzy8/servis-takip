using ServisTakip.Domain.Normalizasyon;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>
/// Liste arama kutusuna yazılanın çözümlenmiş hâli (I4): iş emri no, müşteri adı ya da IMEI/seri no. Alanlar,
/// veritabanındaki normalize alanlarla aynı biçime getirilir; her alan ayrı ayrı denenir (VEYA).
/// </summary>
/// <param name="IsEmriNo">İş emri numarasında geçen parça (büyük harf).</param>
/// <param name="AdNorm">Müşteri <c>AramaAdi</c> alanında aranacak Türkçe-duyarsız biçim; yalnızca girdide harf varsa.</param>
/// <param name="Imei">Yalnızca rakamlar; yalnızca girdide hiç harf yoksa (aksi hâlde "iPhone 13" tüm IMEI'lerde "13" arar).</param>
/// <param name="SeriNo">Seri no alanında aranacak büyük harfli biçim.</param>
public sealed record IsEmriAramaSorgusu(string IsEmriNo, string? AdNorm, string? Imei, string SeriNo)
{
    public static IsEmriAramaSorgusu? Olustur(string? girdi)
    {
        var temiz = girdi?.Trim();
        if (string.IsNullOrEmpty(temiz))
        {
            return null;
        }

        var harfVar = temiz.Any(char.IsLetter);
        return new IsEmriAramaSorgusu(
            IsEmriNo: temiz.ToUpperInvariant(),
            AdNorm: harfVar ? Normalizer.AramaAdi(temiz) : null,
            Imei: harfVar ? null : Normalizer.Imei(temiz),
            SeriNo: Normalizer.SeriNo(temiz)!);
    }
}
