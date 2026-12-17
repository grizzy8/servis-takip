using System.Globalization;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Sunum;

/// <summary>
/// Ekranlarda ortak gösterim biçimleri: durum adı, para ve tarih. Kültür ayarından bağımsız olarak Türkçe biçim
/// kullanır; tarih UTC saklanır, ekranda Türkiye saatidir (CLAUDE.md kod kuralları).
/// </summary>
public static class Gosterim
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static string DurumAdi(IsEmriDurumu durum) => durum switch
    {
        IsEmriDurumu.Beklemede => "Beklemede",
        IsEmriDurumu.Incelemede => "İncelemede",
        IsEmriDurumu.OnayBekliyor => "Onay Bekliyor",
        IsEmriDurumu.Onarimda => "Onarımda",
        IsEmriDurumu.ParcaBekliyor => "Parça Bekliyor",
        IsEmriDurumu.Hazir => "Hazır",
        IsEmriDurumu.TeslimEdildi => "Teslim Edildi",
        IsEmriDurumu.Onarilamadi => "Onarılamadı",
        IsEmriDurumu.Iptal => "İptal",
        _ => durum.ToString(),
    };

    public static string CihazTuruAdi(CihazTuru tur) => tur switch
    {
        CihazTuru.Telefon => "Telefon",
        CihazTuru.Bilgisayar => "Bilgisayar",
        _ => tur.ToString(),
    };

    /// <summary>Cihaz listesi satırı. IMEI yalnızca telefonda dolu olur; iki IMEI " / " ile birleşir.</summary>
    public static CihazSatiri CihazSatiri(Cihaz c)
    {
        ArgumentNullException.ThrowIfNull(c);
        var imei = c is Telefon t
            ? string.Join(" / ", new[] { t.Imei1, t.Imei2 }.Where(i => i is not null))
            : null;
        return new CihazSatiri(c.Id, c.Tur, c.Marka, c.Model, string.IsNullOrEmpty(imei) ? null : imei, c.SeriNo, c.Aktif);
    }

    public static string Para(decimal tutar) => tutar.ToString("N2", Tr) + " ₺";

    public static string Tarih(DateTime? utc) =>
        utc is { } t ? TurkiyeZamani.Yerel(t).ToString("dd.MM.yyyy HH:mm", Tr) : "-";

    /// <summary>Kabul formunda önceki iş emrinin garanti durumu (I6, GR1): satır satır, kalem başına bitiş günü (Türkiye günü).</summary>
    public static string GarantiMetni(GarantiBilgisi bilgi)
    {
        ArgumentNullException.ThrowIfNull(bilgi);
        if (!bilgi.Gosterilir)
        {
            return "Önceki iş emri için garanti bilgisi yok (iş onarılarak teslim edilmemiş).";
        }

        var satirlar = new List<string> { bilgi.Kapsamda ? "Garanti kapsamında" : "Garanti süresi dolmuş" };
        satirlar.AddRange(bilgi.Satirlar.Select(s => s.Bitis is { } bitis
            ? $"{s.Ad}: {TurkiyeZamani.Yerel(bitis).ToString("dd.MM.yyyy", Tr)} tarihine kadar"
            : $"{s.Ad}: garanti dışı"));
        return string.Join("\n", satirlar);
    }
}
