using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Kimlik;

/// <summary>Girişten sonra uygulamanın tuttuğu kullanıcı bilgisi; parola özeti içermez.</summary>
public sealed record Oturum(int KullaniciId, string KullaniciAdi, string AdSoyad, Rol Rol);
