namespace ServisTakip.Application.Kimlik;

public sealed record GirisSonucu(Oturum? Oturum, string? Mesaj)
{
    public bool Basarili => Oturum is not null;

    public static GirisSonucu Basari(Oturum oturum) => new(oturum, null);

    public static GirisSonucu Hata(string mesaj) => new(null, mesaj);
}
