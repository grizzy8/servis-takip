using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Yonetim;

internal static class YonetimYetkileri
{
    public static void YoneticiOlmali(Oturum yapan, string islem)
    {
        ArgumentNullException.ThrowIfNull(yapan);
        if (yapan.Rol != Rol.Yonetici)
        {
            throw new DomainKuraliException($"{islem} yalnızca Yönetici tarafından yapılır.");
        }
    }

    public static void ResepsiyonVeyaYonetici(Oturum yapan, string islem)
    {
        ArgumentNullException.ThrowIfNull(yapan);
        if (yapan.Rol is not (Rol.Resepsiyon or Rol.Yonetici))
        {
            throw new DomainKuraliException($"{islem} yalnızca Resepsiyon veya Yönetici tarafından yapılır.");
        }
    }
}
