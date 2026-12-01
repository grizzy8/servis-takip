namespace ServisTakip.Domain.Varliklar;

/// <summary>
/// İş emrine eklenen hizmet (işçilik) satırı. Ücret varsayılan olarak katalogdan gelir ve iş emrinde
/// düzenlenebilir (H2); garanti süresi eklendiği anda kopyalanır (B3).
/// </summary>
public sealed class IsEmriHizmeti
{
    private IsEmriHizmeti()
    {
    }

    private IsEmriHizmeti(int isEmriId, HizmetKalemi hizmet, decimal ucret, DateTime eklenmeTarihi)
    {
        IsEmriId = isEmriId;
        HizmetKalemiId = hizmet.Id;
        Ucret = ucret;
        GarantiGun = hizmet.VarsayilanGarantiGun;
        EklenmeTarihi = eklenmeTarihi;
    }

    public int Id { get; private set; }

    public int IsEmriId { get; private set; }

    public int HizmetKalemiId { get; private set; }

    public decimal Ucret { get; private set; }

    public int GarantiGun { get; private set; }

    public DateTime EklenmeTarihi { get; private set; }

    /// <param name="yapan">Yalnızca kilitli (kapanmış) iş emrinde, Yönetici override'ı için gerekir (B2).</param>
    public static IsEmriHizmeti Ekle(IsEmri isEmri, HizmetKalemi hizmet, DateTime simdi, decimal? ucret = null, IslemYapan? yapan = null)
    {
        if (!hizmet.Aktif)
        {
            throw new DomainKuraliException("Pasif hizmet kalemi yeni iş emrine eklenemez.");
        }

        var satirUcreti = Guard.Para(ucret ?? hizmet.VarsayilanUcret, "Ücret");
        var tarih = Guard.Utc(simdi, nameof(simdi));
        isEmri.KapanisKilidiniUygula("Hizmet eklendi", yapan);

        return new IsEmriHizmeti(isEmri.Id, hizmet, satirUcreti, tarih);
    }

    public void UcretDegistir(IsEmri isEmri, decimal yeniUcret, IslemYapan? yapan = null)
    {
        if (isEmri.Id != IsEmriId)
        {
            throw new DomainKuraliException("Hizmet satırı bu iş emrine ait değil.");
        }

        var temiz = Guard.Para(yeniUcret, "Ücret");
        isEmri.KapanisKilidiniUygula("Hizmet ücreti değiştirildi", yapan);

        Ucret = temiz;
    }
}
