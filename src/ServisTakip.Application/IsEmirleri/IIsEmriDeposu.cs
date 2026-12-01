using ServisTakip.Application.Depolar;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.IsEmirleri;

public interface IIsEmriDeposu : IRepository<IsEmri>
{
    /// <summary>PostgreSQL sequence'inden bir sonraki sıra numarası (eşzamanlı çağrılarda benzersiz; rollback'te boşluk kalabilir).</summary>
    Task<long> SiradakiNumaraAsync(CancellationToken ct = default);

    /// <summary>İş emrindeki parça ve hizmet satırları ile anlık garanti süreleri.</summary>
    Task<IReadOnlyList<GarantiKalemi>> GarantiKalemleriAsync(int isEmriId, CancellationToken ct = default);
}
