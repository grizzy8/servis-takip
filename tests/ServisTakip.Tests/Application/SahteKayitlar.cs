using ServisTakip.Application.IsEmirleri;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Application;

/// <summary>Kilitli iş emri yazma işlemlerinin bellek içi sahtesi; yapılan çağrıları kaydeder.</summary>
internal sealed class SahteKayitlar(
    Dictionary<int, (Parca Parca, int Stok)>? parcalar = null,
    Dictionary<int, HizmetKalemi>? hizmetler = null) : IKilitliKayitlar
{
    private readonly Dictionary<int, (Parca Parca, int Stok)> _parcalar = parcalar ?? [];
    private readonly Dictionary<int, HizmetKalemi> _hizmetler = hizmetler ?? [];

    public Dictionary<int, int> Stoklar { get; } = (parcalar ?? []).ToDictionary(p => p.Key, p => p.Value.Stok);
    public List<KullanilanParca> Eklenen { get; } = [];
    public List<KullanilanParca> Kaldirilan { get; } = [];
    public List<StokHareketi> Hareketler { get; } = [];
    public List<IsEmriHizmeti> EklenenHizmetler { get; } = [];
    public List<IsEmriHizmeti> KaldirilanHizmetler { get; } = [];
    public List<Odeme> EklenenOdemeler { get; } = [];

    public Parca? ParcaKilitleVeGetir(int parcaId) => _parcalar.TryGetValue(parcaId, out var p) ? p.Parca : null;

    public bool StokDus(int parcaId, int adet)
    {
        if (Stoklar[parcaId] < adet) { return false; }
        Stoklar[parcaId] -= adet;
        return true;
    }

    public void StokArttir(int parcaId, int adet) => Stoklar[parcaId] += adet;
    public void Ekle(KullanilanParca satir) => Eklenen.Add(satir);
    public void Ekle(StokHareketi hareket) => Hareketler.Add(hareket);
    public void Kaldir(KullanilanParca satir) => Kaldirilan.Add(satir);

    public HizmetKalemi? HizmetKalemiGetir(int hizmetKalemiId) => _hizmetler.GetValueOrDefault(hizmetKalemiId);
    public void Ekle(IsEmriHizmeti satir) => EklenenHizmetler.Add(satir);
    public void Kaldir(IsEmriHizmeti satir) => KaldirilanHizmetler.Add(satir);
    public void Ekle(Odeme odeme) => EklenenOdemeler.Add(odeme);
}
