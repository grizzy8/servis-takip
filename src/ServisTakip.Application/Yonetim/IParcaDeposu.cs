using ServisTakip.Application.Depolar;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Yonetim;

public interface IParcaDeposu : IRepository<Parca>
{
    /// <summary>
    /// Parça satırı kilitliyken (tek transaction) stok işlemini uygular ve hareketi birlikte yazar; böylece
    /// eşzamanlı bir iş emri stok düşümüyle çakışıp stok kaybolmaz (P2, P4).
    /// </summary>
    Task<StokHareketi> StokIslemiAsync(int parcaId, Func<Parca, StokHareketi> islem, CancellationToken ct = default);

    /// <summary>Aktif ve stoğu kritik eşiğe eşit ya da altında olan parçalar (P5).</summary>
    Task<IReadOnlyList<Parca>> KritikStoktakilerAsync(CancellationToken ct = default);
}
