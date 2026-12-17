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

    public Parca Tohumla(string ad, decimal fiyat, int stok, int garantiGun = 90, bool aktif = true)
    {
        var p = new Parca(ad, "Tür", fiyat, 1, garantiGun);
        IdAta(p, ++_id);
        if (stok > 0) { p.StokGirisiYap(stok, 1, DateTime.UtcNow); }
        if (!aktif) { p.Pasiflestir(); }
        Liste.Add(p);
        return p;
    }

    public Task<Parca?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(Liste.SingleOrDefault(p => p.Id == id));
    public Task<IReadOnlyList<Parca>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Parca>>([.. Liste]);
    public Task<Parca> AddAsync(Parca varlik, CancellationToken ct = default) => throw new NotSupportedException();
    public Task UpdateAsync(Parca varlik, CancellationToken ct = default) => Task.CompletedTask;
    public Task<StokHareketi> StokIslemiAsync(int parcaId, Func<Parca, StokHareketi> islem, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<IReadOnlyList<Parca>> KritikStoktakilerAsync(CancellationToken ct = default) => throw new NotSupportedException();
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
    public Task<HizmetKalemi> AddAsync(HizmetKalemi varlik, CancellationToken ct = default) => throw new NotSupportedException();
    public Task UpdateAsync(HizmetKalemi varlik, CancellationToken ct = default) => Task.CompletedTask;
}
