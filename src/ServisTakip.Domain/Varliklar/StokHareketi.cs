using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Varliklar;

/// <summary>
/// Parça stoğundaki her değişikliğin kaydı. Miktar işaretlidir: giriş +, çıkış −.
/// İşaret kuralları fabrika metotlarında ve veritabanı CHECK kısıtında (docs/veri-modeli.md §7) uygulanır.
/// </summary>
public sealed class StokHareketi
{
    private StokHareketi()
    {
    }

    private StokHareketi(int parcaId, int miktar, StokHareketTuru tur, int? isEmriId, int kullaniciId, DateTime tarih, string? not)
    {
        ParcaId = parcaId;
        Miktar = miktar;
        Tur = tur;
        IsEmriId = isEmriId;
        KullaniciId = kullaniciId;
        Tarih = Guard.Utc(tarih, nameof(tarih));
        Not = Guard.IsteBagliMetin(not, "Stok notu", AlanSinirlari.StokNotu);
    }

    public int Id { get; private set; }

    public int ParcaId { get; private set; }

    public int Miktar { get; private set; }

    public StokHareketTuru Tur { get; private set; }

    public int? IsEmriId { get; private set; }

    public int KullaniciId { get; private set; }

    public DateTime Tarih { get; private set; }

    public string? Not { get; private set; }

    public static StokHareketi Giris(int parcaId, int miktar, int kullaniciId, DateTime tarih, string? not = null) =>
        new(parcaId, Pozitif(miktar), StokHareketTuru.Giris, null, kullaniciId, tarih, not);

    public static StokHareketi IsEmriKullanim(int parcaId, int adet, int isEmriId, int kullaniciId, DateTime tarih) =>
        new(parcaId, -Pozitif(adet), StokHareketTuru.IsEmriKullanim, isEmriId, kullaniciId, tarih, null);

    public static StokHareketi IsEmriGeriAlma(int parcaId, int adet, int isEmriId, int kullaniciId, DateTime tarih) =>
        new(parcaId, Pozitif(adet), StokHareketTuru.IsEmriGeriAlma, isEmriId, kullaniciId, tarih, null);

    public static StokHareketi Duzeltme(int parcaId, int fark, int kullaniciId, DateTime tarih, string? not = null) =>
        fark == 0
            ? throw new DomainKuraliException("Düzeltme miktarı sıfır olamaz.")
            : new(parcaId, fark, StokHareketTuru.Duzeltme, null, kullaniciId, tarih, not);

    private static int Pozitif(int miktar) =>
        miktar <= 0
            ? throw new DomainKuraliException("Miktar sıfırdan büyük olmalıdır.")
            : miktar;
}
