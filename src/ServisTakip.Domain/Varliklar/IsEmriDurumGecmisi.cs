using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Varliklar;

/// <summary>İş emrinin her durum değişikliğinin kaydı. Yalnızca <see cref="IsEmri"/> oluşturur.</summary>
public sealed class IsEmriDurumGecmisi
{
    private IsEmriDurumGecmisi()
    {
    }

    internal IsEmriDurumGecmisi(
        IsEmriDurumu? eskiDurum,
        IsEmriDurumu yeniDurum,
        int kullaniciId,
        DateTime tarih,
        bool yoneticiMudahalesi,
        string? neden)
    {
        if (eskiDurum == yeniDurum)
        {
            throw new DomainKuraliException("Eski ve yeni durum aynı olamaz.");
        }

        if (yoneticiMudahalesi && string.IsNullOrWhiteSpace(neden))
        {
            throw new DomainKuraliException("Yönetici müdahalesinde neden zorunludur.");
        }

        EskiDurum = eskiDurum;
        YeniDurum = yeniDurum;
        KullaniciId = kullaniciId;
        Tarih = Guard.Utc(tarih, nameof(tarih));
        YoneticiMudahalesi = yoneticiMudahalesi;
        Neden = Guard.IsteBagliMetin(neden, "Neden", AlanSinirlari.DurumNedeni);
    }

    public int Id { get; private set; }

    public int IsEmriId { get; private set; }

    public IsEmriDurumu? EskiDurum { get; private set; }

    public IsEmriDurumu YeniDurum { get; private set; }

    public int KullaniciId { get; private set; }

    public DateTime Tarih { get; private set; }

    public bool YoneticiMudahalesi { get; private set; }

    public string? Neden { get; private set; }
}
