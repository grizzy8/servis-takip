using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Sunum;

/// <summary>Cihaz ekleme/düzenleme penceresinin presenter'a gösterdiği yüz.</summary>
public interface ICihazFormGorunumu
{
    CihazTuru Tur { get; }

    string Marka { get; }

    string Model { get; }

    string? Imei1 { get; }

    string? Imei2 { get; }

    string? SeriNo { get; }

    string? DonanimNotu { get; }

    bool Mesgul { set; }

    /// <summary>Düzenleme modunda mevcut cihazı forma yükler; görünüm türü kilitler (tür sonradan değişmez).</summary>
    void Doldur(Cihaz cihaz);

    void HataGoster(string mesaj);

    /// <summary>Aynı IMEI/seri nolu cihazları gösterip "yine de kaydet" onayı ister (C3).</summary>
    bool TekrarOnayiIste(IReadOnlyList<string> mevcutKayitlar);

    void KayitTamamlandi(int cihazId);
}
