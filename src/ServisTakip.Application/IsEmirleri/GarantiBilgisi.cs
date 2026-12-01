namespace ServisTakip.Application.IsEmirleri;

/// <param name="Gosterilir">Yalnızca sonucu Onarıldı olan, teslim edilmiş iş emrinde garanti gösterilir (GR1).</param>
/// <param name="Kapsamda">Garantisi süren en az bir kalem var mı.</param>
/// <param name="Satirlar">Kalem başına bitiş; <c>Bitis</c> boşsa "garanti dışı".</param>
public sealed record GarantiBilgisi(bool Gosterilir, bool Kapsamda, IReadOnlyList<GarantiSatiri> Satirlar)
{
    public static GarantiBilgisi Gosterilmez { get; } = new(false, false, []);
}

public sealed record GarantiSatiri(string Ad, DateTime? Bitis);
