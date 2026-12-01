namespace ServisTakip.Application.Kimlik;

public interface IParolaOzetleyici
{
    string Ozetle(string parola);

    /// <summary>Bozuk özet durumunda hata fırlatmaz, false döner.</summary>
    bool Dogrula(string parola, string ozet);
}
