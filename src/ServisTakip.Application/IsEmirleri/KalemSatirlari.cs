using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.IsEmirleri;

/// <param name="GarantiBitis">Yalnızca Onarıldı sonuçlu, teslim edilmiş iş emrinde dolar (GR1); süre 0 ise de null ("garanti dışı").</param>
public sealed record ParcaSatiri(
    int Id, int ParcaId, string Ad, int Adet, decimal BirimFiyat, int GarantiGun, DateTime EklenmeTarihi, DateTime? GarantiBitis = null)
{
    public decimal Tutar => Adet * BirimFiyat;
}

public sealed record HizmetSatiri(
    int Id, int HizmetKalemiId, string Ad, decimal Ucret, int GarantiGun, DateTime EklenmeTarihi, DateTime? GarantiBitis = null);

public sealed record OdemeSatiri(
    int Id, OdemeTuru Tur, OdemeYontemi Yontem, decimal Tutar, DateTime Tarih, string KullaniciAdSoyad, string? Not);
