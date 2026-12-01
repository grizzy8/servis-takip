namespace ServisTakip.Domain.Varliklar;

/// <summary>İşçilik/hizmet kataloğu (H1). Silinmez, pasifleştirilir (H3).</summary>
public sealed class HizmetKalemi
{
    private HizmetKalemi()
    {
    }

    public HizmetKalemi(string ad, decimal varsayilanUcret, int varsayilanGarantiGun)
    {
        DegerleriAta(ad, varsayilanUcret, varsayilanGarantiGun);
        Aktif = true;
    }

    public int Id { get; private set; }

    public string Ad { get; private set; } = null!;

    public decimal VarsayilanUcret { get; private set; }

    /// <summary>0 = garanti dışı (örn. yazılım işlemi).</summary>
    public int VarsayilanGarantiGun { get; private set; }

    /// <summary>PostgreSQL <c>xmin</c>: kayıt okunduktan sonra başkası değiştirdiyse güncelleme reddedilir (kayıp güncelleme olmaz).</summary>
    public uint Surum { get; private set; }

    public bool Aktif { get; private set; }

    public void Guncelle(string ad, decimal varsayilanUcret, int varsayilanGarantiGun) =>
        DegerleriAta(ad, varsayilanUcret, varsayilanGarantiGun);

    public void Pasiflestir() => Aktif = false;

    public void Aktiflestir() => Aktif = true;

    private void DegerleriAta(string ad, decimal ucret, int garantiGun)
    {
        var yeniAd = Guard.DoluMetin(ad, "Hizmet adı", AlanSinirlari.HizmetAdi);
        var yeniUcret = Guard.Para(ucret, "Ücret");
        var yeniGaranti = Guard.GarantiGun(garantiGun, "Garanti süresi");

        Ad = yeniAd;
        VarsayilanUcret = yeniUcret;
        VarsayilanGarantiGun = yeniGaranti;
    }
}
