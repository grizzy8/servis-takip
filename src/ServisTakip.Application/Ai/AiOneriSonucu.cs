using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Ai;

/// <summary>
/// Sınıflandırma sonucu. <see cref="KategoriId"/> yalnızca <see cref="AiSonucDurumu.Onerildi"/> durumunda dolu olur
/// (iş emrindeki CK_IsEmri_AiOneriTutarliligi ile aynı kural). <see cref="Mesaj"/> kullanıcıya gösterilecek sade metindir.
/// </summary>
public sealed record AiOneriSonucu(AiSonucDurumu Durum, int? KategoriId, string? Mesaj);
