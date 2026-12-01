namespace ServisTakip.Domain.Varliklar;

/// <summary>Arıza sınıflandırma kategorisi (örn. Ekran, Batarya). AI önerisi ve tahmini süre buna bağlıdır.</summary>
public sealed class ArizaKategorisi
{
    private ArizaKategorisi()
    {
    }

    public ArizaKategorisi(string ad, int tahminiSureSaat)
    {
        Ad = Guard.DoluMetin(ad, "Kategori adı", AlanSinirlari.KategoriAdi);
        TahminiSureSaat = SureKontrolu(tahminiSureSaat);
        Aktif = true;
    }

    public int Id { get; private set; }

    public string Ad { get; private set; } = null!;

    public int TahminiSureSaat { get; private set; }

    public bool Aktif { get; private set; }

    public void TahminiSureDegistir(int saat) => TahminiSureSaat = SureKontrolu(saat);

    public void Pasiflestir() => Aktif = false;

    public void Aktiflestir() => Aktif = true;

    private static int SureKontrolu(int saat) =>
        saat <= 0
            ? throw new DomainKuraliException("Tahmini süre sıfırdan büyük olmalıdır.")
            : saat;
}
