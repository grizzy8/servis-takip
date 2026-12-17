namespace ServisTakip.Application.Sunum;

/// <summary>Müşteriler sayfasının presenter'a gösterdiği yüz: solda arama + liste, sağda müşteri kartı.</summary>
public interface IMusteriSayfasiGorunumu
{
    string AramaMetni { get; }

    bool PasifleriGoster { get; }

    bool Mesgul { set; }

    /// <summary>
    /// Listeyi yeniler ve <paramref name="seciliId"/> satırını seçer. Görünüm, bu çağrı sırasında oluşan seçim
    /// olaylarını presenter'a iletmemelidir (döngü olmasın).
    /// </summary>
    void MusterileriGoster(IReadOnlyList<MusteriSatiri> satirlar, int? seciliId);

    /// <summary><c>null</c> kartı boşaltır (seçim yok).</summary>
    void KartiGoster(MusteriKarti? karti);

    void AramayiTemizle();

    void HataGoster(string mesaj);

    bool OnayIste(string soru);

    /// <summary>Müşteri formunu açar (<c>null</c> = yeni); kaydedilen müşterinin kimliğini döner, vazgeçildiyse <c>null</c>.</summary>
    int? MusteriFormunuAc(int? musteriId);

    /// <summary>Cihaz formunu açar (<paramref name="cihazId"/> <c>null</c> = yeni); kaydedilen cihazın kimliği ya da <c>null</c>.</summary>
    int? CihazFormunuAc(int musteriId, int? cihazId);
}
