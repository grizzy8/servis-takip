namespace ServisTakip.Domain;

/// <summary>
/// Metin alanlarının en çok karakter sayıları. Hem varlık doğrulaması (<c>Guard</c>) hem de veritabanı eşlemeleri
/// (<c>HasMaxLength</c>) bu sabitleri kullanır; böylece ikisi birbirinden ayrışamaz ve aşım, veritabanı hatası
/// yerine anlaşılır bir <see cref="DomainKuraliException"/> olarak döner.
/// </summary>
public static class AlanSinirlari
{
    public const int KategoriAdi = 100;
    public const int Marka = 100;
    public const int Model = 100;
    public const int SeriNo = 64;
    public const int Imei = 20;

    /// <summary>IMEI domain kuralı: 14 (IMEI gövdesi) ile 16 (IMEISV) hane; 15 standarttır. Sütun (<see cref="Imei"/>) daha geniştir.</summary>
    public const int ImeiEnAz = 14;

    public const int ImeiEnCok = 16;

    /// <summary>Normalleştirilmiş telefonun en az rakam sayısı (yurt dışı ve sabit hat dahil kısa numaralar kabul).</summary>
    public const int TelefonEnAzRakam = 7;

    public const int KullaniciAdiEnAz = 3;

    public const int EnCokStok = 1_000_000;
    public const int DonanimNotu = 1000;
    public const int HizmetAdi = 200;
    public const int IsEmriNo = 32;
    public const int ArizaSikayeti = 2000;
    public const int Aksesuarlar = 1000;
    public const int OnDurum = 1000;
    public const int ArizaTespiti = 2000;
    public const int DurumNedeni = 1000;
    public const int KilitIslemi = 200;
    public const int KilitNedeni = 1000;
    public const int ParcaTuru = 64;
    public const int KullaniciAdi = 64;
    public const int ParolaOzeti = 256;
    public const int AdSoyad = 200;
    public const int Telefon = 40;
    public const int Eposta = 254;
    public const int MusteriNotu = 2000;
    public const int OdemeNotu = 500;
    public const int ParcaAdi = 200;
    public const int UyumluModelNotu = 500;
    public const int StokNotu = 500;

    /// <summary>Garanti süresinin üst sınırı (gün): 10 yıl; katalogdaki yazım hatası (örn. 9999999) sonradan tarih taşmasına yol açmasın.</summary>
    public const int EnCokGarantiGun = 3650;

    /// <summary>Para alanları <c>numeric(12,2)</c>: en çok bu kadar ondalık basamak saklanır.</summary>
    public const int ParaOndalikBasamak = 2;

    /// <summary>Tek bir para değerinin makul üst sınırı (₺); sütun kapasitesinin (milyarlar) çok altındadır.</summary>
    public const decimal EnCokPara = 10_000_000m;
}
