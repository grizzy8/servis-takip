using System.Globalization;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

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

    public static string Para(decimal tutar) => tutar.ToString("N2", Tr) + " ₺";

    public static string Tarih(DateTime? utc) =>
        utc is { } t ? TurkiyeZamani.Yerel(t).ToString("dd.MM.yyyy HH:mm", Tr) : "-";
}
