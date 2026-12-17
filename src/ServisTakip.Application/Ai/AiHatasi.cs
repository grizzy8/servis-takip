namespace ServisTakip.Application.Ai;

/// <summary>Sağlayıcıya ulaşılamadı, kimlik/kota reddedildi ya da yanıt engellendi. Uygulama bunu "AI kapalı" gibi ele alır.</summary>
public sealed class AiHatasi : Exception
{
    public AiHatasi(string mesaj)
        : base(mesaj)
    {
    }

    public AiHatasi(string mesaj, Exception ic)
        : base(mesaj, ic)
    {
    }
}
