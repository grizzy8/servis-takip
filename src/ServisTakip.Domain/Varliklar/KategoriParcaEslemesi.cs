namespace ServisTakip.Domain.Varliklar;

/// <summary>Arıza kategorisi → olası parça türü eşlemesi (A1). Parça önerisi modelden değil bu tablodan gelir.</summary>
public sealed class KategoriParcaEslemesi
{
    private KategoriParcaEslemesi()
    {
    }

    public KategoriParcaEslemesi(int arizaKategorisiId, string parcaTuru)
    {
        ArizaKategorisiId = arizaKategorisiId;
        ParcaTuru = Guard.DoluMetin(parcaTuru, "Parça türü", AlanSinirlari.ParcaTuru);
    }

    public int Id { get; private set; }

    public int ArizaKategorisiId { get; private set; }

    /// <summary><see cref="Parca.ParcaTuru"/> ile eşleşir (FK yok; bilinen sınır, docs/veri-modeli.md §11).</summary>
    public string ParcaTuru { get; private set; } = null!;
}
