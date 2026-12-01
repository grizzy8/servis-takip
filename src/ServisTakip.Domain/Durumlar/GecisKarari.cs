namespace ServisTakip.Domain.Durumlar;

/// <summary>Bir durum geçişi isteğinin sonucu.</summary>
public enum GecisKarari
{
    /// <summary>Geçiş tanımlı ve bu rol yapabilir.</summary>
    Izinli,

    /// <summary>Geçiş tanımlı değil; yalnızca Yönetici neden girerek yapabilir (D3).</summary>
    YoneticiMudahalesiGerekli,

    /// <summary>Geçiş tanımlı ama bu rolün yetkisi yok (D5).</summary>
    RolYetkisiYok,

    /// <summary>Geçiş tanımlı değil ve bu rol override yapamaz ya da hedef mevcut durumla aynı.</summary>
    Gecersiz,
}
