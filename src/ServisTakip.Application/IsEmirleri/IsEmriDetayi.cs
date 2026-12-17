using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>İş emri detay ekranının okuma modeli: ham veri + tek formülle hesaplanmış toplam, ödenen ve bakiye.</summary>
public sealed record IsEmriDetayi(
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
    decimal Toplam,
    decimal NetOdenen,
    decimal Bakiye,
    IReadOnlyList<ParcaSatiri> Parcalar,
    IReadOnlyList<HizmetSatiri> Hizmetler,
    IReadOnlyList<OdemeSatiri> Odemeler,
    bool GarantiGosterilir,
    IReadOnlyList<DurumGecmisiSatiri> DurumGecmisi,
    AiSonucDurumu AiDurum,
    int? AiOnerilenKategoriId,
    int? OnayliKategoriId)
{
    internal static IsEmriDetayi Olustur(
        IsEmriDetayHam h, decimal toplam, decimal netOdenen,
        IReadOnlyList<ParcaSatiri> parcalar, IReadOnlyList<HizmetSatiri> hizmetler, bool garantiGosterilir) => new(
        h.Id, h.IsEmriNo, h.Durum, h.Sonuc, h.AcilisTarihi, h.TeslimTarihi, h.MusteriId, h.MusteriAdSoyad, h.MusteriTelefon,
        h.CihazId, h.CihazTuru, h.CihazMarka, h.CihazModel, h.Imei1, h.Imei2, h.SeriNo,
        h.TeknisyenId, h.TeknisyenAdSoyad, h.OlusturanAdSoyad, h.ArizaSikayeti, h.Aksesuarlar, h.OnDurum,
        h.KilitHesapOnayi, h.VeriKaybiOnayi, h.ArizaTespiti, h.TahminiUcret, h.MuayeneUcretiAlinir, h.MuayeneUcreti,
        h.OncekiIsEmriId, h.OncekiIsEmriNo, toplam, netOdenen, toplam - netOdenen,
        parcalar, hizmetler, h.Odemeler, garantiGosterilir, h.DurumGecmisi,
        h.AiDurum, h.AiOnerilenKategoriId, h.OnayliKategoriId);
}
