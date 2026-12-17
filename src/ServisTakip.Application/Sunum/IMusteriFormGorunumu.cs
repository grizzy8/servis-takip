namespace ServisTakip.Application.Sunum;

/// <summary>Müşteri ekleme/düzenleme penceresinin presenter'a gösterdiği yüz.</summary>
public interface IMusteriFormGorunumu
{
    string AdSoyad { get; }

    string Telefon { get; }

    string? Eposta { get; }

    string? Not { get; }

    bool Mesgul { set; }

    void Doldur(string adSoyad, string telefon, string? eposta, string? not);

    void HataGoster(string mesaj);

    /// <summary>Aynı telefonlu kayıtları gösterip "yine de kaydet" onayı ister (M3).</summary>
    bool TekrarOnayiIste(IReadOnlyList<string> mevcutKayitlar);

    void KayitTamamlandi(int musteriId);
}
