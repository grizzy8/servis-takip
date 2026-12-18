using System.Globalization;
using ServisTakip.Application.Ai;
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

    public static string AiDurumMetni(AiSonucDurumu durum, string? onerilenKategori) => durum switch
    {
        AiSonucDurumu.Onerildi => "AI önerisi: " + (onerilenKategori ?? "bilinmeyen kategori"),
        AiSonucDurumu.EminDegil => "AI emin değil; kategoriyi elle seçin.",
        AiSonucDurumu.Kapali => "AI önerisi alınamadı; yeniden deneyebilir ya da kategoriyi elle seçebilirsiniz.",
        _ => "AI önerisi henüz alınmadı.",
    };

    /// <summary>
    /// Kategorinin süre ve olası parça türleri (A1): modelden değil, kategori tablosundan gelir. <paramref name="onayli"/>
    /// false ise kategori yalnızca öneri/seçimdir; henüz onaylanmamış olduğu başlıkta söylenir.
    /// </summary>
    public static string KategoriOzeti(KategoriBilgisi? kategori, bool onayli = true) =>
        kategori is null
            ? "Onaylı kategori yok."
            : $"{(onayli ? "Onaylı" : "Onaylanmamış")} kategori: {kategori.Ad} · Tahmini süre: {kategori.TahminiSureSaat} saat · Olası parça türleri: "
              + (kategori.ParcaTurleri.Count == 0 ? "-" : string.Join(", ", kategori.ParcaTurleri));

    /// <summary>
    /// İş emri listesinde etkin süzgeçlerin özeti; liste boş geldiğinde "neden boş" sorusunu yanıtlar. Hiç süzgeç
    /// yoksa <c>null</c>. Teknisyen rolünde teknisyen süzgeci yoktur (kendi işleri zaten kısıtlıdır).
    /// </summary>
    public static string? SuzgecOzeti(IsEmriFiltreSecimi filtre, bool teknisyenMi)
    {
        var parcalar = new List<string>();
        if (filtre.Durum.Durumlar is { Count: > 0 } durumlar)
        {
            parcalar.Add("Durum = " + string.Join(", ", durumlar.Select(DurumAdi)));
        }

        if (!teknisyenMi && (filtre.Teknisyen.TeknisyenId is not null || filtre.Teknisyen.SadeceAtanmamis))
        {
            parcalar.Add("Teknisyen = " + filtre.Teknisyen.Baslik);
        }

        if (filtre.Baslangic is { } bas)
        {
            parcalar.Add("Açılış ≥ " + bas.ToString("dd.MM.yyyy"));
        }

        if (filtre.Bitis is { } bit)
        {
            parcalar.Add("Açılış ≤ " + bit.ToString("dd.MM.yyyy"));
        }

        if (!string.IsNullOrWhiteSpace(filtre.Arama))
        {
            parcalar.Add($"Arama = \"{filtre.Arama.Trim()}\"");
        }

        return parcalar.Count == 0
            ? null
            : "Kayıt bulunamadı. Etkin süzgeçler: " + string.Join("; ", parcalar)
              + ". Tüm kayıtları görmek için \"Süzgeçleri temizle\"ye basın.";
    }

    public static string RolAdi(Rol rol) => rol switch
    {
        Rol.Resepsiyon => "Resepsiyon",
        Rol.Teknisyen => "Teknisyen",
        Rol.Yonetici => "Yönetici",
        _ => rol.ToString(),
    };

    public static string OdemeTuruAdi(OdemeTuru tur) => tur switch
    {
        OdemeTuru.Kapora => "Kapora",
        OdemeTuru.Nihai => "Nihai ödeme",
        OdemeTuru.Iade => "İade",
        _ => tur.ToString(),
    };

    public static string OdemeYontemiAdi(OdemeYontemi yontem) => yontem switch
    {
        OdemeYontemi.Nakit => "Nakit",
        OdemeYontemi.Kart => "Kart",
        OdemeYontemi.Havale => "Havale",
        _ => yontem.ToString(),
    };

    /// <summary>
    /// Kalem satırında garanti bitişi (GR1): garanti yalnızca onarılarak teslim edilmiş iş emrinde gösterilir ("-" değilse);
    /// süresi 0 olan kalem "garanti dışı" yazar.
    /// </summary>
    public static string GarantiBitisi(bool gosterilir, DateTime? bitisUtc) =>
        !gosterilir ? "-" : bitisUtc is { } bitis ? TurkiyeZamani.Yerel(bitis).ToString("dd.MM.yyyy", Tr) : "garanti dışı";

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
