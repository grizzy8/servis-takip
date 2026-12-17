using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Sunum;

/// <summary>Durum süzgeci seçeneği; <see cref="Durumlar"/> boşsa süzgeç yoktur.</summary>
public sealed record DurumSecenegi(string Baslik, IReadOnlyCollection<IsEmriDurumu>? Durumlar);

/// <summary>Teknisyen süzgeci seçeneği: tümü, atanmamış ya da belirli bir teknisyen.</summary>
public sealed record TeknisyenSecenegi(string Baslik, int? TeknisyenId, bool SadeceAtanmamis);

/// <summary>Kullanıcının liste üstünde seçtiği süzgeçler; teknisyen rolünde teknisyen kısmı presenter tarafından ezilir.</summary>
public sealed record IsEmriFiltreSecimi(
    DurumSecenegi Durum,
    TeknisyenSecenegi Teknisyen,
    DateOnly? Baslangic,
    DateOnly? Bitis,
    string? Arama);

public sealed record SayfaBilgisi(int Sayfa, int SayfaSayisi, int ToplamKayit)
{
    public bool OncekiVar => Sayfa > 1;

    public bool SonrakiVar => Sayfa < SayfaSayisi;
}
