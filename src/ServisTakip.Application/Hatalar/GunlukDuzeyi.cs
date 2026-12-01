namespace ServisTakip.Application.Hatalar;

/// <summary>Hatanın günlüğe hangi önemle yazılacağı (Application katmanı günlük kütüphanesine bağlanmaz).</summary>
public enum GunlukDuzeyi
{
    /// <summary>Beklenen, kullanıcıya açıklanabilir durum (kural ihlali, çakışma).</summary>
    Uyari,

    /// <summary>Beklenmeyen hata; ayrıntı incelenmelidir.</summary>
    Hata,
}
