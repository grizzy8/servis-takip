namespace ServisTakip.Application.Hatalar;

/// <summary>
/// Kayıt, siz düzenlerken başka bir kullanıcı tarafından değiştirildiğinde fırlatılır (docs/gereksinimler.md B4).
/// Servisler EF Core'un eşzamanlılık hatasını bu tipe çevirir; böylece üst katmanlar EF'e bağlanmaz.
/// </summary>
public sealed class EszamanliCakismaException : Exception
{
    public EszamanliCakismaException()
        : base("Kayıt başka bir kullanıcı tarafından değiştirildi.")
    {
    }

    public EszamanliCakismaException(Exception innerException)
        : base("Kayıt başka bir kullanıcı tarafından değiştirildi.", innerException)
    {
    }
}
