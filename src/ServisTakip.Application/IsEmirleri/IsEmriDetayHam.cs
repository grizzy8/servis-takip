using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.IsEmirleri;

public sealed record DurumGecmisiSatiri(
    IsEmriDurumu? EskiDurum,
    IsEmriDurumu YeniDurum,
    string KullaniciAdSoyad,
    DateTime Tarih,
    bool YoneticiMudahalesi,
    string? Neden);

/// <summary>
/// Depodan gelen detay satırı: toplamlar henüz hesaplanmamış, yalnızca parça/hizmet/ödeme toplamları var.
/// Toplam ve bakiye formülü yalnızca <c>Ucretlendirme</c>'dedir (05 §9).
/// </summary>
public sealed record IsEmriDetayHam(
    int Id,
    string IsEmriNo,
    IsEmriDurumu Durum,
    IsEmriSonucu? Sonuc,
    DateTime AcilisTarihi,
    DateTime? TeslimTarihi,
    int MusteriId,
    string MusteriAdSoyad,
    string MusteriTelefon,
    int CihazId,
    CihazTuru CihazTuru,
    string CihazMarka,
    string CihazModel,
    string? Imei1,
    string? Imei2,
    string? SeriNo,
    int? TeknisyenId,
    string? TeknisyenAdSoyad,
    string OlusturanAdSoyad,
    string ArizaSikayeti,
    string? Aksesuarlar,
    string? OnDurum,
    bool KilitHesapOnayi,
    bool VeriKaybiOnayi,
    string? ArizaTespiti,
    decimal? TahminiUcret,
    bool MuayeneUcretiAlinir,
    decimal MuayeneUcreti,
    int? OncekiIsEmriId,
    string? OncekiIsEmriNo,
    decimal ParcaToplami,
    decimal HizmetToplami,
    decimal KaporaVeNihai,
    decimal Iade,
    IReadOnlyList<DurumGecmisiSatiri> DurumGecmisi);
