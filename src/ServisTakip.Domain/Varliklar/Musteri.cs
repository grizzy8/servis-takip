using ServisTakip.Domain.Normalizasyon;

namespace ServisTakip.Domain.Varliklar;

/// <summary>
/// Cihazını onarıma getiren kişi. <see cref="TelefonNorm"/> ve <see cref="AramaAdi"/> kaynak alan
/// değiştiğinde yalnızca bu sınıfın metotlarıyla yeniden hesaplanır (docs/veri-modeli.md §8).
/// </summary>
public sealed class Musteri
{
    private Musteri()
    {
    }

    public Musteri(string adSoyad, string telefon)
    {
        AdSoyadDegistir(adSoyad);
        TelefonDegistir(telefon);
        Aktif = true;
    }

    public int Id { get; private set; }

    public string AdSoyad { get; private set; } = null!;

    /// <summary>Kullanıcının girdiği hâliyle gösterilir.</summary>
    public string Telefon { get; private set; } = null!;

    public string TelefonNorm { get; private set; } = null!;

    public string AramaAdi { get; private set; } = null!;

    public string? Eposta { get; private set; }

    public string? Not { get; private set; }

    /// <summary>PostgreSQL <c>xmin</c>: kayıt okunduktan sonra başkası değiştirdiyse güncelleme reddedilir (kayıp güncelleme olmaz).</summary>
    public uint Surum { get; private set; }

    public bool Aktif { get; private set; }

    public void AdSoyadDegistir(string adSoyad)
    {
        var temiz = Guard.DoluMetin(adSoyad, "Ad soyad", AlanSinirlari.AdSoyad);
        AdSoyad = temiz;
        AramaAdi = Normalizer.AramaAdi(temiz);
    }

    public void TelefonDegistir(string telefon)
    {
        var temiz = Guard.DoluMetin(telefon, "Telefon", AlanSinirlari.Telefon);
        var norm = Normalizer.Telefon(temiz);
        if (norm.Length < AlanSinirlari.TelefonEnAzRakam)
        {
            throw new DomainKuraliException($"Telefon en az {AlanSinirlari.TelefonEnAzRakam} rakam içermelidir.");
        }

        Telefon = temiz;
        TelefonNorm = norm;
    }

    public void IletisimNotuGuncelle(string? eposta, string? not)
    {
        Eposta = Guard.IsteBagliMetin(eposta, "E-posta", AlanSinirlari.Eposta);
        Not = Guard.IsteBagliMetin(not, "Müşteri notu", AlanSinirlari.MusteriNotu);
    }

    public void Pasiflestir() => Aktif = false;

    public void Aktiflestir() => Aktif = true;
}
