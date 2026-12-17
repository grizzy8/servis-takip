using ServisTakip.Application.Ai;
using ServisTakip.Application.Depolar;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application;

internal sealed class SahteParcaKatalogu : IParcaDeposu
{
    public List<Parca> Liste { get; } = [];
    private int _id;

    public Parca Tohumla(string ad, decimal fiyat, int stok, int garantiGun = 90, bool aktif = true, string tur = "Tür", int kritikEsik = 1)
    {
        var p = new Parca(ad, tur, fiyat, kritikEsik, garantiGun);
        IdAta(p, ++_id);
        if (stok > 0) { p.StokGirisiYap(stok, 1, DateTime.UtcNow); }
        if (!aktif) { p.Pasiflestir(); }
        Liste.Add(p);
        return p;
    }

    public Task<Parca?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(Liste.SingleOrDefault(p => p.Id == id));
    public Task<IReadOnlyList<Parca>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Parca>>([.. Liste]);
    public Task<Parca> AddAsync(Parca varlik, CancellationToken ct = default)
    {
        IdAta(varlik, ++_id);
        Liste.Add(varlik);
        return Task.FromResult(varlik);
    }

    public Task UpdateAsync(Parca varlik, CancellationToken ct = default) => Task.CompletedTask;

    public Task<StokHareketi> StokIslemiAsync(int parcaId, Func<Parca, StokHareketi> islem, CancellationToken ct = default)
    {
        var parca = Liste.SingleOrDefault(p => p.Id == parcaId) ?? throw new DomainKuraliException("Parça bulunamadı.");
        return Task.FromResult(islem(parca));
    }

    public Task<IReadOnlyList<Parca>> KritikStoktakilerAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Parca>>([.. Liste.Where(p => p.Aktif && p.KritikStoktaMi)]);
}

internal sealed class SahteHizmetKatalogu : IRepository<HizmetKalemi>
{
    public List<HizmetKalemi> Liste { get; } = [];
    private int _id;

    public HizmetKalemi Tohumla(string ad, decimal ucret, int garantiGun = 30, bool aktif = true)
    {
        var h = new HizmetKalemi(ad, ucret, garantiGun);
        IdAta(h, ++_id);
        if (!aktif) { h.Pasiflestir(); }
        Liste.Add(h);
        return h;
    }

    public Task<HizmetKalemi?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(Liste.SingleOrDefault(h => h.Id == id));
    public Task<IReadOnlyList<HizmetKalemi>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<HizmetKalemi>>([.. Liste]);
    public Task<HizmetKalemi> AddAsync(HizmetKalemi varlik, CancellationToken ct = default)
    {
        IdAta(varlik, ++_id);
        Liste.Add(varlik);
        return Task.FromResult(varlik);
    }

    public Task UpdateAsync(HizmetKalemi varlik, CancellationToken ct = default) => Task.CompletedTask;
}

internal sealed class SahteKategoriKatalogu : IRepository<ArizaKategorisi>
{
    public List<ArizaKategorisi> Liste { get; } = [];
    private int _id;

    public ArizaKategorisi Tohumla(string ad, int saat = 2, bool aktif = true)
    {
        var k = new ArizaKategorisi(ad, saat);
        IdAta(k, ++_id);
        if (!aktif) { k.Pasiflestir(); }
        Liste.Add(k);
        return k;
    }

    public Task<ArizaKategorisi?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(Liste.SingleOrDefault(k => k.Id == id));
    public Task<IReadOnlyList<ArizaKategorisi>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ArizaKategorisi>>([.. Liste]);
    public Task<ArizaKategorisi> AddAsync(ArizaKategorisi varlik, CancellationToken ct = default) => throw new NotSupportedException();
    public Task UpdateAsync(ArizaKategorisi varlik, CancellationToken ct = default) => throw new NotSupportedException();
}

internal sealed class SahteKategoriParcaEslemeleri : IRepository<KategoriParcaEslemesi>
{
    public List<KategoriParcaEslemesi> Liste { get; } = [];

    public void Tohumla(int kategoriId, string parcaTuru) => Liste.Add(new KategoriParcaEslemesi(kategoriId, parcaTuru));

    public Task<KategoriParcaEslemesi?> GetByIdAsync(int id, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<IReadOnlyList<KategoriParcaEslemesi>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<KategoriParcaEslemesi>>([.. Liste]);
    public Task<KategoriParcaEslemesi> AddAsync(KategoriParcaEslemesi varlik, CancellationToken ct = default) => throw new NotSupportedException();
    public Task UpdateAsync(KategoriParcaEslemesi varlik, CancellationToken ct = default) => throw new NotSupportedException();
}

internal sealed class SahteAiSaglayici : IAiService
{
    public bool Etkin { get; set; } = true;
    public string Cevap { get; set; } = """{"kategori":"Ekran"}""";
    public bool Hata { get; set; }
    public int CagriSayisi { get; private set; }

    public Task<string> JsonUretAsync(AiIstegi istek, CancellationToken ct = default)
    {
        CagriSayisi++;
        return Hata ? Task.FromException<string>(new AiHatasi("baglanti yok")) : Task.FromResult(Cevap);
    }
}
