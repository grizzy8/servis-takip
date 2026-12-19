namespace ServisTakip.Domain.Varliklar;

/// <summary>
/// İş emrine eklenen parça satırı. Birim fiyat ve garanti süresi eklendiği anda kataloktan
/// kopyalanır; sonraki katalog değişiklikleri satırı etkilemez (B3). Stok düşümü bu sınıfın değil,
/// servis katmanındaki atomik güncellemenin işidir (docs/veri-modeli.md §9).
/// </summary>
public sealed class KullanilanParca
{
    private KullanilanParca()
    {
    }

    private KullanilanParca(int isEmriId, Parca parca, int adet, DateTime eklenmeTarihi)
    {
        IsEmriId = isEmriId;
        ParcaId = parca.Id;
        Adet = adet;
        BirimFiyat = parca.BirimFiyat;
        GarantiGun = parca.VarsayilanGarantiGun;
        EklenmeTarihi = eklenmeTarihi;
    }

    public int Id { get; private set; }

    public int IsEmriId { get; private set; }

    public int ParcaId { get; private set; }

    public int Adet { get; private set; }

    public decimal BirimFiyat { get; private set; }

    public int GarantiGun { get; private set; }

    public DateTime EklenmeTarihi { get; private set; }

    /// <summary>Satır tutarı: adet × birim fiyat.</summary>
    public decimal Tutar => Adet * BirimFiyat;

    /// <param name="yapan">Yalnızca kilitli (kapanmış) iş emrinde, Yönetici override'ı için gerekir (B2).</param>
    public static KullanilanParca Ekle(IsEmri isEmri, Parca parca, int adet, DateTime simdi, IslemYapan? yapan = null)
    {
        if (!parca.Aktif)
        {
            throw new DomainKuraliException("Pasif parça yeni iş emrine eklenemez.");
        }

        if (adet <= 0)
        {
            throw new DomainKuraliException("Adet sıfırdan büyük olmalıdır.");
        }

        var tarih = Guard.Utc(simdi, nameof(simdi));
        isEmri.KapanisKilidiniUygula("Parça eklendi", yapan);

        return new KullanilanParca(isEmri.Id, parca, adet, tarih);
    }
}
