namespace ServisTakip.Domain.Varliklar;

/// <summary>
/// Yöneticinin kapanış kilidini (B2) aşarak yaptığı değişikliğin denetim kaydı: kim, ne zaman, ne yaptı, neden.
/// Durum geçmişi gibi yalnızca <see cref="IsEmri"/> tarafından oluşturulur ve değiştirilmez.
/// </summary>
public sealed class KapanisKilidiMudahalesi
{
    private KapanisKilidiMudahalesi()
    {
    }

    internal KapanisKilidiMudahalesi(int kullaniciId, DateTime tarih, string islem, string neden)
    {
        KullaniciId = kullaniciId;
        Tarih = Guard.Utc(tarih, nameof(tarih));
        Islem = Guard.DoluMetin(islem, "İşlem", AlanSinirlari.KilitIslemi);
        Neden = Guard.DoluMetin(neden, "Neden", AlanSinirlari.KilitNedeni);
    }

    public int Id { get; private set; }

    public int IsEmriId { get; private set; }

    public int KullaniciId { get; private set; }

    public DateTime Tarih { get; private set; }

    public string Islem { get; private set; } = null!;

    public string Neden { get; private set; } = null!;
}
