using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Normalizasyon;

namespace ServisTakip.Domain.Varliklar;

/// <summary>
/// Onarılacak cihaz. EF Core'da tek tabloda (TPH) <see cref="Tur"/> ayrıştırıcısıyla
/// <see cref="Telefon"/> ve <see cref="Bilgisayar"/> olarak tutulur.
/// İş emri olan cihazın sahibi değiştirilmez; yeni sahip için yeni cihaz açılır (C5), bu yüzden
/// <see cref="MusteriId"/> için değiştirici metot yoktur.
/// </summary>
public abstract class Cihaz
{
    private protected Cihaz()
    {
    }

    private protected Cihaz(int musteriId, CihazTuru tur, string marka, string model, string? seriNo)
    {
        MusteriId = musteriId;
        Tur = tur;
        Marka = Guard.DoluMetin(marka, "Marka", AlanSinirlari.Marka);
        Model = Guard.DoluMetin(model, "Model", AlanSinirlari.Model);
        SeriNo = Guard.EnCok(Normalizer.SeriNo(seriNo), "Seri no", AlanSinirlari.SeriNo);
        Aktif = true;
    }

    public int Id { get; private set; }

    public int MusteriId { get; private set; }

    public CihazTuru Tur { get; private set; }

    public string Marka { get; private set; } = null!;

    public string Model { get; private set; } = null!;

    public string? SeriNo { get; private set; }

    /// <summary>PostgreSQL <c>xmin</c>: kayıt okunduktan sonra başkası değiştirdiyse güncelleme reddedilir (kayıp güncelleme olmaz).</summary>
    public uint Surum { get; private set; }

    public bool Aktif { get; private set; }

    public void BilgiGuncelle(string marka, string model, string? seriNo)
    {
        var yeniMarka = Guard.DoluMetin(marka, "Marka", AlanSinirlari.Marka);
        var yeniModel = Guard.DoluMetin(model, "Model", AlanSinirlari.Model);
        var yeniSeriNo = Guard.EnCok(Normalizer.SeriNo(seriNo), "Seri no", AlanSinirlari.SeriNo);

        Marka = yeniMarka;
        Model = yeniModel;
        SeriNo = yeniSeriNo;
    }

    public void Pasiflestir() => Aktif = false;

    public void Aktiflestir() => Aktif = true;
}
