namespace ServisTakip.Application.Depolar;

/// <summary>
/// Yalnızca basit okuma/ekleme/güncelleme işleri için genel depo. Silme yoktur: kayıtlar silinmez,
/// pasifleştirilir (B1). İş kuralı gerektiren sorgular (arama, kilitli işlemler) kendi depo arayüzünde durur.
/// </summary>
public interface IRepository<T>
    where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<T>> ListAsync(CancellationToken ct = default);

    Task<T> AddAsync(T varlik, CancellationToken ct = default);

    Task UpdateAsync(T varlik, CancellationToken ct = default);
}
