using ServisTakip.Application.IsEmirleri;

namespace ServisTakip.Application.Sunum;

/// <summary>İş emri kabul penceresinin presenter'a gösterdiği yüz (I1, I6).</summary>
public interface IIsEmriKabulGorunumu
{
    string MusteriAramaMetni { get; }

    string ArizaSikayeti { get; }

    string? Aksesuarlar { get; }

    string? OnDurum { get; }

    bool KilitHesapOnayi { get; }

    bool VeriKaybiOnayi { get; }

    decimal MuayeneUcreti { get; }

    bool MuayeneUcretiAlinir { get; }

    bool Mesgul { set; }

    void MusterileriGoster(IReadOnlyList<MusteriSatiri> musteriler, int? seciliId);

    /// <summary>Seçili müşterinin yalnızca aktif cihazları.</summary>
    void CihazlariGoster(IReadOnlyList<CihazSatiri> cihazlar, int? seciliId);

    /// <summary>Seçili cihazın teslim edilmiş önceki iş emirleri (I6); boş liste "önceki yok" demektir.</summary>
    void OncekiIsEmirleriniGoster(IReadOnlyList<IsEmriListeSatiri> isEmirleri);

    /// <summary>Önceki iş emri seçilince garanti özeti; <c>null</c> alanı temizler.</summary>
    void GarantiGoster(string? metin);

    void AramayiTemizle();

    void HataGoster(string mesaj);

    int? MusteriFormunuAc();

    int? CihazFormunuAc(int musteriId);

    void KayitTamamlandi(int isEmriId, string isEmriNo);
}
