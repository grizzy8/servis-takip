using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Raporlar;

/// <summary>Depodan gelen ham ödeme kaydı (R1); ay gruplaması ve Türkiye saati servistedir.</summary>
public sealed record OdemeKaydi(DateTime TarihUtc, OdemeTuru Tur, decimal Tutar);

public sealed record DurumAdedi(IsEmriDurumu Durum, int Adet);

public sealed record ParcaKullanimi(int ParcaId, string Ad, int ToplamAdet, int IsEmriSayisi);

/// <param name="Alinan">Kapora + Nihai.</param>
/// <param name="Net">Alınan − İade (R1).</param>
public sealed record AylikGelirSatiri(int Yil, int Ay, decimal Alinan, decimal Iade, decimal Net);

public sealed record AylikGelirRaporu(DateOnly Baslangic, DateOnly Bitis, IReadOnlyList<AylikGelirSatiri> Aylar, decimal ToplamNet);

public sealed record AcikIsEmriRaporu(DateOnly Baslangic, DateOnly Bitis, IReadOnlyList<DurumAdedi> Durumlar, int Toplam);

public sealed record ParcaKullanimRaporu(DateOnly Baslangic, DateOnly Bitis, IReadOnlyList<ParcaKullanimi> Parcalar);
