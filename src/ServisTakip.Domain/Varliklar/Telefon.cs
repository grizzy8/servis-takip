using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Normalizasyon;

namespace ServisTakip.Domain.Varliklar;

public sealed class Telefon : Cihaz
{
    private Telefon()
    {
    }

    public Telefon(
        int musteriId,
        string marka,
        string model,
        string? imei1 = null,
        string? imei2 = null,
        string? seriNo = null)
        : base(musteriId, CihazTuru.Telefon, marka, model, seriNo)
    {
        ImeiGuncelle(imei1, imei2);
    }

    /// <summary>Yalnızca rakam saklanır.</summary>
    public string? Imei1 { get; private set; }

    /// <summary>Çift SIM'li telefonlarda ikinci IMEI; isteğe bağlı.</summary>
    public string? Imei2 { get; private set; }

    public void ImeiGuncelle(string? imei1, string? imei2)
    {
        var yeniImei1 = Guard.EnCok(Normalizer.Imei(imei1), "IMEI 1", AlanSinirlari.Imei);
        var yeniImei2 = Guard.EnCok(Normalizer.Imei(imei2), "IMEI 2", AlanSinirlari.Imei);

        Imei1 = yeniImei1;
        Imei2 = yeniImei2;
    }
}
