namespace ServisTakip.Infrastructure.Tohum;

/// <summary>İlk yönetici bilgileri; User Secrets ya da ortam değişkeninden gelir, repoya yazılmaz.</summary>
public sealed record TohumSecenekleri(string? YoneticiKullaniciAdi, string? YoneticiParola)
{
    public const string KullaniciAdiAnahtari = "Seed:YoneticiKullaniciAdi";
    public const string ParolaAnahtari = "Seed:YoneticiParola";
}
