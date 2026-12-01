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
        var yeniImei1 = ImeiKontrolu(Normalizer.Imei(imei1), "IMEI 1");
        var yeniImei2 = ImeiKontrolu(Normalizer.Imei(imei2), "IMEI 2");
        if (yeniImei1 is not null && yeniImei1 == yeniImei2)
        {
            throw new DomainKuraliException("IMEI 1 ve IMEI 2 aynı olamaz.");
        }

        Imei1 = yeniImei1;
        Imei2 = yeniImei2;
    }

    private static string? ImeiKontrolu(string? imei, string alanAdi) =>
        imei is not null && imei.Length is < AlanSinirlari.ImeiEnAz or > AlanSinirlari.ImeiEnCok
            ? throw new DomainKuraliException(
                $"{alanAdi} {AlanSinirlari.ImeiEnAz} ile {AlanSinirlari.ImeiEnCok} rakam arasında olmalıdır.")
            : imei;
}
