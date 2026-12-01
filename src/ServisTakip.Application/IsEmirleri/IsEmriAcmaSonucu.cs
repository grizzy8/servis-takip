using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.IsEmirleri;

/// <param name="OncekiGaranti">Önceki iş emri seçildiyse onun garanti durumu; yoksa null.</param>
public sealed record IsEmriAcmaSonucu(IsEmri IsEmri, GarantiBilgisi? OncekiGaranti);
