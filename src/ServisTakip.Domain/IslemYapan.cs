using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain;

/// <summary>
/// Kapanış kilidini (B2) aşabilecek bir işlemi yapan kişinin bilgisi: kim, hangi rolle, ne zaman, neden.
/// Kilitsiz (açık) iş emrinde verilmesi gerekmez.
/// </summary>
public sealed record IslemYapan(Rol Rol, int KullaniciId, DateTime Zaman, string? KilitNedeni = null);
