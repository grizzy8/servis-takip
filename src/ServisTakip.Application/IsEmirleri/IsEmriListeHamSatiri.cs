using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>
/// Depodan gelen satır: toplamlar henüz hesaplanmamış, yalnızca parça/hizmet/ödeme toplamları var. Toplam ve
/// bakiye formülü yalnızca <c>Ucretlendirme</c>'dedir; SQL'e kopyalanmaz (docs/veri-modeli.md §9).
/// </summary>
public sealed record IsEmriListeHamSatiri(
    int Id,
    string IsEmriNo,
    IsEmriDurumu Durum,
    IsEmriSonucu? Sonuc,
    DateTime AcilisTarihi,
    DateTime? TeslimTarihi,
    int MusteriId,
    string MusteriAdSoyad,
    int CihazId,
    string CihazMarka,
    string CihazModel,
    int? TeknisyenId,
    string? TeknisyenAdSoyad,
    bool MuayeneUcretiAlinir,
    decimal MuayeneUcreti,
    decimal ParcaToplami,
    decimal HizmetToplami,
    decimal KaporaVeNihai,
    decimal Iade);

public sealed record IsEmriHamSayfa(IReadOnlyList<IsEmriListeHamSatiri> Satirlar, int ToplamKayit);
