using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.IsEmirleri;

public sealed record IsEmriListeSatiri(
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
    decimal Toplam,
    decimal NetOdenen,
    decimal Bakiye);

public sealed record IsEmriListeSonucu(IReadOnlyList<IsEmriListeSatiri> Satirlar, int ToplamKayit, int Sayfa, int SayfaBoyutu)
{
    public int SayfaSayisi => SayfaBoyutu <= 0 ? 0 : (int)Math.Ceiling(ToplamKayit / (double)SayfaBoyutu);
}
