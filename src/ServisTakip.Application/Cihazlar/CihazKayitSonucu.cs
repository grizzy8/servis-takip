using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Cihazlar;

/// <summary>
/// Ekleme/güncelleme sonucu. Aynı IMEI ya da seri no başka bir cihazda varsa ve kullanıcı onaylamadıysa kayıt yapılmaz;
/// arayüz <see cref="TekrarEdenCihazlar"/> ile uyarı gösterir, onay gelirse işlemi onaylı tekrarlar (C3).
/// </summary>
public sealed record CihazKayitSonucu(Cihaz? Cihaz, IReadOnlyList<Cihaz> TekrarEdenCihazlar)
{
    public bool Kaydedildi => Cihaz is not null;
}
