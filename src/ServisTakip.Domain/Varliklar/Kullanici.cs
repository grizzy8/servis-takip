using System.Text.RegularExpressions;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Normalizasyon;

namespace ServisTakip.Domain.Varliklar;

/// <summary>Uygulamayı kullanan kişi. Silinmez, pasifleştirilir (K3).</summary>
public sealed partial class Kullanici
{
    private Kullanici()
    {
    }

    public Kullanici(string kullaniciAdi, string parolaHash, string adSoyad, Rol rol)
    {
        var ad = Normalizer.KullaniciAdi(kullaniciAdi);
        if (!KullaniciAdiDeseni().IsMatch(ad))
        {
            throw new DomainKuraliException(
                "Kullanıcı adı yalnızca küçük harf (a-z), rakam, nokta ve alt çizgi içerebilir.");
        }

        if (ad.Length < AlanSinirlari.KullaniciAdiEnAz)
        {
            throw new DomainKuraliException($"Kullanıcı adı en az {AlanSinirlari.KullaniciAdiEnAz} karakter olmalıdır.");
        }

        if (!ad.Any(char.IsAsciiLetterOrDigit))
        {
            throw new DomainKuraliException("Kullanıcı adı en az bir harf ya da rakam içermelidir.");
        }

        KullaniciAdi = Guard.EnCok(ad, "Kullanıcı adı", AlanSinirlari.KullaniciAdi)!;
        ParolaHash = Guard.DoluMetin(parolaHash, "Parola özeti", AlanSinirlari.ParolaOzeti);
        AdSoyad = Guard.DoluMetin(adSoyad, "Ad soyad", AlanSinirlari.AdSoyad);
        Rol = rol;
        Aktif = true;
    }

    public int Id { get; private set; }

    public string KullaniciAdi { get; private set; } = null!;

    public string ParolaHash { get; private set; } = null!;

    public string AdSoyad { get; private set; } = null!;

    public Rol Rol { get; private set; }

    /// <summary>PostgreSQL <c>xmin</c>: kayıt okunduktan sonra başkası değiştirdiyse güncelleme reddedilir (kayıp güncelleme olmaz).</summary>
    public uint Surum { get; private set; }

    public bool Aktif { get; private set; }

    public void ParolaHashDegistir(string yeniHash) =>
        ParolaHash = Guard.DoluMetin(yeniHash, "Parola özeti", AlanSinirlari.ParolaOzeti);

    /// <summary>
    /// Rolü değiştirir (K3). Açık iş emri olan teknisyenin rolünün değişmesi ya da yöneticinin kendi rolünü
    /// düşürmesi gibi kurallar kullanıcı yönetimi servisinde (C8) denetlenir; burada yalnızca geçerli rol aranır.
    /// </summary>
    public void RolDegistir(Rol yeniRol) =>
        Rol = Enum.IsDefined(yeniRol)
            ? yeniRol
            : throw new DomainKuraliException("Geçersiz rol.");

    public void Pasiflestir() => Aktif = false;

    public void Aktiflestir() => Aktif = true;

    [GeneratedRegex("^[a-z0-9._]+$", RegexOptions.CultureInvariant)]
    private static partial Regex KullaniciAdiDeseni();
}
