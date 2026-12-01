using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Varliklar;

/// <summary>
/// Kapora, nihai ödeme ya da iade. Eklendikten sonra değiştirilmez ve silinmez (O7); hatalı kayıt
/// yalnızca ters kayıtla (iade) düzeltilir, bu yüzden değiştirici metot yoktur. Tutar her zaman pozitiftir,
/// işareti <see cref="Tur"/> belirler. Kapanış kilidine takılmaz (B2).
/// </summary>
public sealed class Odeme
{
    private Odeme()
    {
    }

    private Odeme(int isEmriId, OdemeTuru tur, OdemeYontemi yontem, decimal tutar, int kullaniciId, DateTime tarih, string? not)
    {
        IsEmriId = isEmriId;
        Tur = tur;
        Yontem = yontem;
        Tutar = tutar;
        KullaniciId = kullaniciId;
        Tarih = tarih;
        Not = Guard.IsteBagliMetin(not, "Ödeme notu", AlanSinirlari.OdemeNotu);
    }

    public int Id { get; private set; }

    public int IsEmriId { get; private set; }

    public OdemeTuru Tur { get; private set; }

    public OdemeYontemi Yontem { get; private set; }

    public decimal Tutar { get; private set; }

    public DateTime Tarih { get; private set; }

    public int KullaniciId { get; private set; }

    public string? Not { get; private set; }

    /// <param name="mevcutNetOdenen">İşlem kilidi altında hesaplanmış net ödenen; iade bunu aşamaz (O3).</param>
    public static Odeme Olustur(
        IsEmri isEmri,
        OdemeTuru tur,
        OdemeYontemi yontem,
        decimal tutar,
        int kullaniciId,
        DateTime tarih,
        decimal mevcutNetOdenen,
        string? not = null)
    {
        if (tutar <= 0)
        {
            throw new DomainKuraliException("Ödeme tutarı sıfırdan büyük olmalıdır.");
        }

        Guard.Para(tutar, "Ödeme tutarı");
        Guard.TanimliDeger(tur, "Ödeme türü");
        Guard.TanimliDeger(yontem, "Ödeme yöntemi");

        if (tur == OdemeTuru.Iade && tutar > mevcutNetOdenen)
        {
            throw new DomainKuraliException("İade, alınmış net ödemeyi aşamaz.");
        }

        return new Odeme(isEmri.Id, tur, yontem, tutar, kullaniciId, Guard.Utc(tarih, nameof(tarih)), not);
    }
}
