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
        Imei1 = Normalizer.Imei(imei1);
        Imei2 = Normalizer.Imei(imei2);
    }
}
