namespace ServisTakip.Application.Raporlar;

/// <summary>Rapor sorguları. Tüm aralıklar UTC, başlangıç dahil, bitiş hariçtir.</summary>
public interface IRaporDeposu
{
    /// <summary>R1: aralıktaki tüm ödemeler (tür ve tutar), tarihe göre.</summary>
    Task<IReadOnlyList<OdemeKaydi>> OdemeleriGetirAsync(DateTime baslangicUtc, DateTime bitisUtcHaric, CancellationToken ct = default);

    /// <summary>R2: açılış tarihi aralıkta olan, durumu Teslim Edildi olmayan iş emirleri, duruma göre adet.</summary>
    Task<IReadOnlyList<DurumAdedi>> AcikIsEmriSayilariAsync(DateTime baslangicUtc, DateTime bitisUtcHaric, CancellationToken ct = default);

    /// <summary>R4: sonucu Onarıldı olan iş emirlerinde, parçanın eklendiği tarih aralıkta olan kullanımlar; parçaya göre toplam, çoktan aza, en çok <paramref name="ilk"/> kayıt.</summary>
    Task<IReadOnlyList<ParcaKullanimi>> ParcaKullanimlariAsync(DateTime baslangicUtc, DateTime bitisUtcHaric, int ilk, CancellationToken ct = default);
}
