using BCryptLib = BCrypt.Net.BCrypt;
using ServisTakip.Application.Kimlik;

namespace ServisTakip.Infrastructure.Kimlik;

/// <summary>
/// BCrypt ile parola özeti (K1). "Enhanced" mod parolayı önce SHA-384 ile özetler; böylece BCrypt'in
/// 72 baytlık sınırı yüzünden uzun parolaların kuyruğu yok sayılmaz.
/// </summary>
public sealed class BCryptParolaOzetleyici : IParolaOzetleyici
{
    public const int VarsayilanMaliyet = 12;
    private const int EnAzMaliyet = 4;
    private const int EnCokMaliyet = 31;

    private readonly int _maliyet;

    public BCryptParolaOzetleyici(int maliyet = VarsayilanMaliyet)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maliyet, EnAzMaliyet);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maliyet, EnCokMaliyet);
        _maliyet = maliyet;
    }

    public string Ozetle(string parola) => BCryptLib.EnhancedHashPassword(parola, _maliyet);

    public bool Dogrula(string parola, string ozet)
    {
        try
        {
            return BCryptLib.EnhancedVerify(parola, ozet);
        }
        catch (Exception hata) when (hata is ArgumentException or BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }
}
