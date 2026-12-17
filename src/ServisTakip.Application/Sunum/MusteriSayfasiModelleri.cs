using ServisTakip.Application.IsEmirleri;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Sunum;

/// <summary>Müşteri listesindeki bir satır.</summary>
public sealed record MusteriSatiri(int Id, string AdSoyad, string Telefon, bool Aktif);

/// <summary>Müşteri kartındaki cihaz satırı. IMEI yalnızca telefonda dolu olur; iki IMEI " / " ile birleşir.</summary>
public sealed record CihazSatiri(int Id, CihazTuru Tur, string Marka, string Model, string? Imei, string? SeriNo, bool Aktif);

/// <summary>Müşteri kartı (M2): bilgiler, tüm cihazlar (pasifler dahil, işaretli) ve iş emri geçmişi.</summary>
public sealed record MusteriKarti(
    int Id,
    string AdSoyad,
    string Telefon,
    string? Eposta,
    string? Not,
    bool Aktif,
    IReadOnlyList<CihazSatiri> Cihazlar,
    IReadOnlyList<IsEmriListeSatiri> IsEmirleri);
