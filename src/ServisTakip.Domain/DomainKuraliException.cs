namespace ServisTakip.Domain;

/// <summary>
/// Bir iş kuralı ihlal edildiğinde fırlatılır. Mesaj kullanıcıya gösterilebilir (Türkçe, sızıntı içermez).
/// </summary>
public sealed class DomainKuraliException : Exception
{
    public DomainKuraliException(string message)
        : base(message)
    {
    }
}
