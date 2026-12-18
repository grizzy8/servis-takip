using ServisTakip.Application.IsEmirleri;

namespace ServisTakip.Application.Sunum;

/// <summary>İş emri listesi sayfasının presenter'a gösterdiği yüz (I4).</summary>
public interface IIsEmriListeGorunumu
{
    IsEmriFiltreSecimi Filtre { get; }

    bool Mesgul { set; }

    /// <param name="teknisyenler"><c>null</c> ise teknisyen süzgeci gizlenir (teknisyen yalnızca kendi iş emirlerini görür).</param>
    void ArayuzuKur(IReadOnlyList<DurumSecenegi> durumlar, IReadOnlyList<TeknisyenSecenegi>? teknisyenler, bool yeniIsEmriGorunur);

    /// <summary>Liste boş geldiğinde gösterilecek açıklama (etkin süzgeçler); <c>null</c> ise genel "kayıt yok" metni.</summary>
    void BosSonucNotuAyarla(string? not);

    void SatirlariGoster(IReadOnlyList<IsEmriListeSatiri> satirlar, SayfaBilgisi sayfa, int? seciliId);

    /// <summary>Tüm süzgeçleri "hepsi" konumuna ve arama kutusunu boşa getirir.</summary>
    void FiltreleriSifirla();

    void HataGoster(string mesaj);

    /// <summary>Kabul formunu açar; açılan iş emrinin kimliğini döner, vazgeçildiyse <c>null</c>.</summary>
    int? KabulFormunuAc();

    /// <summary>Detay penceresini açar (kapanana dek bekler); içindeki bir işlem veriyi değiştirdiyse <c>true</c> döner.</summary>
    bool DetayFormunuAc(int isEmriId);
}
