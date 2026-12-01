using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.IsEmirleri;

/// <param name="YoneticiNedeni">Tanımsız geçiş ya da bakiyeli teslim için yönetici müdahale nedeni (D3, D4).</param>
/// <param name="Sonuc">Yönetici, açık bir durumdan doğrudan Teslim Edildi'ye geçirirken sonucu kendisi seçer (I8).</param>
/// <param name="Muayene">Yalnızca İptal/Onarılamadı'ya geçerken muayene ücretini değiştirmek için (O2).</param>
public sealed record DurumDegistirmeIstegi(
    int IsEmriId,
    IsEmriDurumu Hedef,
    string? YoneticiNedeni = null,
    IsEmriSonucu? Sonuc = null,
    MuayeneDegisikligi? Muayene = null);
