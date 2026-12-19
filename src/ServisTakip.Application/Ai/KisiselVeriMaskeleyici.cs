using System.Text.RegularExpressions;

namespace ServisTakip.Application.Ai;

/// <summary>
/// AI'ya giden her metinde telefon, e-posta ve IMEI kalıplarını maskeler (A6). Yalnızca kalıp yakalar:
/// serbest metindeki ad-soyad yakalanmaz (bilinen sınır, docs/proje-anlatimi.md). Güvenli tarafta kalmak için
/// 7 ve üzeri rakamlık her dizi maskelenir; bu yüzden tarih gibi uzun rakam dizileri de maskelenebilir.
/// </summary>
public static partial class KisiselVeriMaskeleyici
{
    public const string TelefonEtiketi = "[TELEFON]";
    public const string EpostaEtiketi = "[E-POSTA]";
    public const string ImeiEtiketi = "[IMEI]";
    public const string NumaraEtiketi = "[NUMARA]";

    private const int TelefonEnAzRakam = 7;
    private const int ImeiEnAzRakam = 14;
    private const int ImeiEnCokRakam = 16;
    private const int UluslararasiEnCokRakam = 15; // E.164 üst sınırı (ülke kodu dahil)

    public static string Maskele(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin))
        {
            return string.Empty;
        }

        // E-posta önce: içindeki rakamlar telefon gibi yakalanıp adres yarım maskelenmesin.
        var sonuc = EpostaDeseni().Replace(metin.Trim(), EpostaEtiketi);
        return RakamDizisiDeseni().Replace(sonuc, RakamDizisiniMaskele);
    }

    private static string RakamDizisiniMaskele(Match eslesme)
    {
        var rakam = eslesme.Value.Count(char.IsAsciiDigit);

        // "+90 ..." ve "0090 ..." uluslararası numaradır; 14-15 haneye ulaşsa da IMEI değil, telefondur.
        if (rakam is >= ImeiEnAzRakam and <= UluslararasiEnCokRakam && UluslararasiOnekliMi(eslesme.Value))
        {
            return TelefonEtiketi;
        }

        return rakam switch
        {
            < TelefonEnAzRakam => eslesme.Value,
            < ImeiEnAzRakam => TelefonEtiketi,
            <= ImeiEnCokRakam => ImeiEtiketi,
            _ => NumaraEtiketi,
        };
    }

    private static bool UluslararasiOnekliMi(string dizi) =>
        dizi.StartsWith('+') || dizi.StartsWith("00", StringComparison.Ordinal);

    [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}")]
    private static partial Regex EpostaDeseni();

    // Rakamlar arasında en çok iki ayraç (boşluk, nokta, tire, parantez) kabul edilir: "+90 (532) 123-45-67".
    [GeneratedRegex(@"\+?\(?\d(?:[ \u00A0().\-]{0,2}\d)+")]
    private static partial Regex RakamDizisiDeseni();
}
