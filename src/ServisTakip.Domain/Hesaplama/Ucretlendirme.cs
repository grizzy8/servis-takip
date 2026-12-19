using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Domain.Hesaplama;

/// <summary>
/// Toplam ücret ve bakiye hesabı (docs/gereksinimler.md O1-O4). Bu değerler saklanmaz; her seferinde buradan
/// hesaplanır, böylece iki yerde farklı sonuç çıkamaz. Liste ekranları gruplu sorgu sonuçlarını
/// ilkel parametreli aşırı yüklemelere verir.
/// </summary>
public static class Ucretlendirme
{
    /// <summary>
    /// O1/O2. Durumu ya da sonucu Onarılamadı/İptal olan iş emrinde toplam, muayene ücreti alınıyorsa muayene ücreti,
    /// değilse 0'dır; diğer her durumda parça + hizmet toplamıdır (muayene ücreti ayrıca eklenmez).
    /// </summary>
    public static decimal Toplam(
        IsEmriDurumu durum,
        IsEmriSonucu? sonuc,
        bool muayeneUcretiAlinir,
        decimal muayeneUcreti,
        decimal parcaToplami,
        decimal hizmetToplami)
    {
        if (OnarimsizKapanisMi(durum, sonuc))
        {
            return muayeneUcretiAlinir ? muayeneUcreti : 0m;
        }

        return parcaToplami + hizmetToplami;
    }

    public static decimal Toplam(
        IsEmri isEmri,
        IEnumerable<KullanilanParca> parcalar,
        IEnumerable<IsEmriHizmeti> hizmetler) =>
        Toplam(
            isEmri.Durum,
            isEmri.Sonuc,
            isEmri.MuayeneUcretiAlinir,
            isEmri.MuayeneUcreti,
            parcalar.Sum(p => p.Tutar),
            hizmetler.Sum(h => h.Ucret));

    /// <summary>
    /// Geçiş sonrası durum ve sonuca göre toplam: iş emrinin muayene bilgisi aynen kullanılır, durum ve sonuç ise
    /// verilenlerdir. Teslim kontrolü, Sonuç'u geçişle birlikte değiştirdiği için bunu kullanır (D4).
    /// </summary>
    public static decimal Toplam(
        IsEmri isEmri,
        IEnumerable<KullanilanParca> parcalar,
        IEnumerable<IsEmriHizmeti> hizmetler,
        IsEmriDurumu gecisSonrasiDurum,
        IsEmriSonucu? gecisSonrasiSonuc) =>
        Toplam(
            gecisSonrasiDurum,
            gecisSonrasiSonuc,
            isEmri.MuayeneUcretiAlinir,
            isEmri.MuayeneUcreti,
            parcalar.Sum(p => p.Tutar),
            hizmetler.Sum(h => h.Ucret));

    /// <summary>O4: net ödenen = (Kapora + Nihai) − İade.</summary>
    public static decimal NetOdenen(decimal kaporaVeNihai, decimal iade) => kaporaVeNihai - iade;

    public static decimal NetOdenen(IEnumerable<Odeme> odemeler) =>
        odemeler.Sum(o => o.Tur == OdemeTuru.Iade ? -o.Tutar : o.Tutar);

    /// <summary>O4: bakiye = toplam − net ödenen.</summary>
    public static decimal Bakiye(decimal toplam, decimal netOdenen) => toplam - netOdenen;

    private static bool OnarimsizKapanisMi(IsEmriDurumu durum, IsEmriSonucu? sonuc) =>
        durum is IsEmriDurumu.Onarilamadi or IsEmriDurumu.Iptal
        || sonuc is IsEmriSonucu.Onarilamadi or IsEmriSonucu.Iptal;
}
