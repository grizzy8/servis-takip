using ServisTakip.Application.Depolar;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Cihazlar;

public interface ICihazDeposu : IRepository<Cihaz>
{
    /// <summary>
    /// Verilen (normalize) IMEI'lerden biri herhangi bir telefonun <c>Imei1</c> ya da <c>Imei2</c> alanında,
    /// ya da seri no herhangi bir cihazda varsa o cihazları döner (C3). Değerlerin hepsi boşsa boş liste.
    /// </summary>
    Task<IReadOnlyList<Cihaz>> TekrarBulAsync(string? imei1, string? imei2, string? seriNo, int? haricCihazId, CancellationToken ct = default);

    Task<IReadOnlyList<Cihaz>> MusteriCihazlariAsync(int musteriId, bool yalnizcaAktif, CancellationToken ct = default);
}
