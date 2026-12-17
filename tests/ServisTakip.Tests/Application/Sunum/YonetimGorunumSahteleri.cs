using ServisTakip.Application.Sunum;

namespace ServisTakip.Tests.Application.Sunum;

/// <summary>Yönetim sayfalarının ortak sahte görünümü: girdi penceresi sırayla hazır cevaplar döner (null = vazgeçti).</summary>
internal abstract class SahteYonetimGorunumu : IYonetimGorunumu
{
    public bool PasifleriGoster { get; set; }

    public List<bool> MesgulDegerleri { get; } = [];

    public List<string> Hatalar { get; } = [];

    public List<string> Onaylar { get; } = [];

    public bool OnayCevabi { get; set; } = true;

    /// <summary>Sıradaki girdi pencerelerinin cevapları; kuyruk boşsa pencere "vazgeçildi" döner.</summary>
    public Queue<IReadOnlyList<object?>?> Girdiler { get; } = new();

    public List<(string Baslik, IReadOnlyList<AlanTanimi> Alanlar)> GirdiIstekleri { get; } = [];

    /// <summary>Girdi penceresi açıkken çalışır; çift tıklama (yeniden giriş) denemeleri için.</summary>
    public Action? GirdiSirasinda { get; set; }

    public bool Mesgul { set => MesgulDegerleri.Add(value); }

    public void HataGoster(string mesaj) => Hatalar.Add(mesaj);

    public bool OnayIste(string soru)
    {
        Onaylar.Add(soru);
        return OnayCevabi;
    }

    public IReadOnlyList<object?>? GirdiIste(string baslik, IReadOnlyList<AlanTanimi> alanlar)
    {
        GirdiIstekleri.Add((baslik, alanlar));
        GirdiSirasinda?.Invoke();
        return Girdiler.Count > 0 ? Girdiler.Dequeue() : null;
    }
}

internal sealed class SahteParcaGorunumu : SahteYonetimGorunumu, IParcaSayfasiGorunumu
{
    public bool SadeceKritik { get; set; }

    public List<(IReadOnlyList<ParcaYonetimSatiri> Satirlar, int? SeciliId)> Gosterimler { get; } = [];

    public IReadOnlyList<ParcaYonetimSatiri> Son => Gosterimler[^1].Satirlar;

    public void ParcalariGoster(IReadOnlyList<ParcaYonetimSatiri> satirlar, int? seciliId) => Gosterimler.Add((satirlar, seciliId));
}

internal sealed class SahteHizmetGorunumu : SahteYonetimGorunumu, IHizmetSayfasiGorunumu
{
    public List<(IReadOnlyList<HizmetYonetimSatiri> Satirlar, int? SeciliId)> Gosterimler { get; } = [];

    public IReadOnlyList<HizmetYonetimSatiri> Son => Gosterimler[^1].Satirlar;

    public void HizmetleriGoster(IReadOnlyList<HizmetYonetimSatiri> satirlar, int? seciliId) => Gosterimler.Add((satirlar, seciliId));
}

internal sealed class SahteKullaniciGorunumu : SahteYonetimGorunumu, IKullaniciSayfasiGorunumu
{
    public List<(IReadOnlyList<KullaniciYonetimSatiri> Satirlar, int? SeciliId)> Gosterimler { get; } = [];

    public IReadOnlyList<KullaniciYonetimSatiri> Son => Gosterimler[^1].Satirlar;

    public void KullanicilariGoster(IReadOnlyList<KullaniciYonetimSatiri> satirlar, int? seciliId) => Gosterimler.Add((satirlar, seciliId));
}
