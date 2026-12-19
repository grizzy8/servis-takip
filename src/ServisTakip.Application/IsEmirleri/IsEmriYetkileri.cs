using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>Kalem (parça, hizmet) ve ödeme işlemlerinin ortak rol kuralları (docs/alan-sozlugu.md, D5, K4).</summary>
internal static class IsEmriYetkileri
{
    /// <summary>Parça ve hizmet satırı işlemi: Teknisyen ya da Yönetici.</summary>
    public static void KalemIslemiYapabilir(Oturum yapan, string islemAdi)
    {
        ArgumentNullException.ThrowIfNull(yapan);

        if (yapan.Rol is not (Rol.Teknisyen or Rol.Yonetici))
        {
            throw new DomainKuraliException($"{islemAdi} yalnızca Teknisyen veya Yönetici tarafından yapılır.");
        }
    }

    /// <summary>Teknisyen yalnızca kendisine atanan iş emrinde işlem yapar (D5); kilit altında, iş emri okunduktan sonra çağrılır.</summary>
    public static void TeknisyenKendiIsEmrinde(IsEmri isEmri, Oturum yapan)
    {
        if (yapan.Rol == Rol.Teknisyen && isEmri.TeknisyenId != yapan.KullaniciId)
        {
            throw new DomainKuraliException("Teknisyen yalnızca kendisine atanan iş emrinde bu işlemi yapabilir.");
        }
    }

    public static IslemYapan IslemYapani(Oturum yapan, DateTime simdi, string? kilitNedeni) =>
        new(yapan.Rol, yapan.KullaniciId, simdi, kilitNedeni);
}
