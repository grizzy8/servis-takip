using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Varliklar;

public sealed class Bilgisayar : Cihaz
{
    private Bilgisayar()
    {
    }

    public Bilgisayar(int musteriId, string marka, string model, string? seriNo = null, string? donanimNotu = null)
        : base(musteriId, CihazTuru.Bilgisayar, marka, model, seriNo)
    {
        DonanimNotuDegistir(donanimNotu);
    }

    public string? DonanimNotu { get; private set; }

    public void DonanimNotuDegistir(string? donanimNotu) =>
        DonanimNotu = Guard.IsteBagliMetin(donanimNotu, "Donanım notu", AlanSinirlari.DonanimNotu);
}
