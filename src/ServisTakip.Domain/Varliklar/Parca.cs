namespace ServisTakip.Domain.Varliklar;

/// <summary>
/// Onarımda kullanılan parça kataloğu. <see cref="StokMiktari"/> kart düzenlemesiyle değişmez;
/// yalnızca stok girişi/düzeltmesi (bu sınıf) ya da iş emri kullanımı (atomik SQL güncellemesi,
/// servis katmanı) değiştirir. Silinmez, pasifleştirilir (P6).
/// </summary>
public sealed class Parca
{
    private Parca()
    {
    }

    public Parca(string ad, string parcaTuru, decimal birimFiyat, int kritikStokEsigi, int varsayilanGarantiGun, string? uyumluModelNotu = null)
    {
        KartDegerleriniAta(ad, parcaTuru, uyumluModelNotu, birimFiyat, kritikStokEsigi, varsayilanGarantiGun);
        StokMiktari = 0;
        Aktif = true;
    }

    public int Id { get; private set; }

    public string Ad { get; private set; } = null!;

    public string ParcaTuru { get; private set; } = null!;

    public string? UyumluModelNotu { get; private set; }

    public int StokMiktari { get; private set; }

    /// <summary>Kataloğun güncel fiyatı; iş emrine eklenirken satıra kopyalanır (B3).</summary>
    public decimal BirimFiyat { get; private set; }

    public int KritikStokEsigi { get; private set; }

    public int VarsayilanGarantiGun { get; private set; }

    public bool Aktif { get; private set; }

    /// <summary>Eşzamanlılık belirteci (PostgreSQL xmin); EF Core yönetir.</summary>
    public uint Surum { get; private set; }

    /// <summary>Stok kritik eşiğe eşit ya da altındaysa true (P5, karar: eşit de kritik).</summary>
    public bool KritikStoktaMi => StokMiktari <= KritikStokEsigi;

    public void KartBilgisiGuncelle(
        string ad,
        string parcaTuru,
        string? uyumluModelNotu,
        decimal birimFiyat,
        int kritikStokEsigi,
        int varsayilanGarantiGun) =>
        KartDegerleriniAta(ad, parcaTuru, uyumluModelNotu, birimFiyat, kritikStokEsigi, varsayilanGarantiGun);

    public StokHareketi StokGirisiYap(int miktar, int kullaniciId, DateTime tarih, string? not = null)
    {
        var hareket = StokHareketi.Giris(Id, miktar, kullaniciId, tarih, not);
        StokMiktari += miktar;
        return hareket;
    }

    public StokHareketi StokDuzeltmesiYap(int fark, int kullaniciId, DateTime tarih, string? not = null)
    {
        var hareket = StokHareketi.Duzeltme(Id, fark, kullaniciId, tarih, not);
        if (StokMiktari + fark < 0)
        {
            throw new DomainKuraliException("Düzeltme stoğu sıfırın altına düşüremez.");
        }

        StokMiktari += fark;
        return hareket;
    }

    public void Pasiflestir() => Aktif = false;

    public void Aktiflestir() => Aktif = true;

    private void KartDegerleriniAta(
        string ad,
        string parcaTuru,
        string? uyumluModelNotu,
        decimal birimFiyat,
        int kritikStokEsigi,
        int varsayilanGarantiGun)
    {
        var yeniAd = Guard.DoluMetin(ad, "Parça adı", AlanSinirlari.ParcaAdi);
        var yeniTur = Guard.DoluMetin(parcaTuru, "Parça türü", AlanSinirlari.ParcaTuru);
        var yeniFiyat = Guard.NegatifOlmayan(birimFiyat, "Birim fiyat");
        var yeniEsik = Guard.NegatifOlmayan(kritikStokEsigi, "Kritik stok eşiği");
        var yeniGaranti = Guard.NegatifOlmayan(varsayilanGarantiGun, "Garanti süresi");

        Ad = yeniAd;
        ParcaTuru = yeniTur;
        UyumluModelNotu = Guard.IsteBagliMetin(uyumluModelNotu, "Uyumlu model notu", AlanSinirlari.UyumluModelNotu);
        BirimFiyat = yeniFiyat;
        KritikStokEsigi = yeniEsik;
        VarsayilanGarantiGun = yeniGaranti;
    }
}
