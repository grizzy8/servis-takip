using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>
/// Kilitli iş emri işleminin içinde, aynı transaction'da yapılan yazma işlemleri. Hata fırlatan bir işlem
/// transaction'ı geri alır; burada yapılan hiçbir değişiklik kalmaz.
/// </summary>
public interface IKilitliKayitlar
{
    /// <summary>
    /// Parça satırını <c>FOR UPDATE</c> ile kilitleyip okur. Kilit sırası her yerde aynıdır: önce iş emri
    /// (çalıştırıcı kilitler), sonra parça (deadlock'u önler).
    /// </summary>
    Parca? ParcaKilitleVeGetir(int parcaId);

    /// <summary>Atomik koşullu düşüm: <c>stok &gt;= adet</c> ise düşer ve true döner, değilse hiçbir şey yapmaz (stok eksiye inmez).</summary>
    bool StokDus(int parcaId, int adet);

    void StokArttir(int parcaId, int adet);

    void Ekle(KullanilanParca satir);

    void Ekle(StokHareketi hareket);

    void Kaldir(KullanilanParca satir);

    /// <summary>Hizmet kataloğu kaydını okur (kilitlenmez; satıra fiyat ve garanti kopyalanır, B3).</summary>
    HizmetKalemi? HizmetKalemiGetir(int hizmetKalemiId);

    void Ekle(IsEmriHizmeti satir);

    void Kaldir(IsEmriHizmeti satir);

    /// <summary>Ödeme kaydı eklenir; eklendikten sonra değiştirilemez ve silinemez (O7), bu yüzden güncelleme/silme yoktur.</summary>
    void Ekle(Odeme odeme);
}
