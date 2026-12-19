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
/// Depodan gelen detay satırı: toplam, bakiye ve garanti bitişi henüz hesaplanmamış; yalnızca ham kalem satırları var.
/// Toplam ve bakiye formülü yalnızca <c>Ucretlendirme</c>'dedir (docs/veri-modeli.md §9).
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
    IReadOnlyList<ParcaSatiri> Parcalar,
    IReadOnlyList<HizmetSatiri> Hizmetler,
    IReadOnlyList<OdemeSatiri> Odemeler,
    IReadOnlyList<DurumGecmisiSatiri> DurumGecmisi,
    AiSonucDurumu AiDurum = AiSonucDurumu.Cagrilmadi,
    int? AiOnerilenKategoriId = null,
    int? OnayliKategoriId = null);
