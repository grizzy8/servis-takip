using ServisTakip.Application.Depolar;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Musteriler;

public interface IMusteriDeposu : IRepository<Musteri>
{
    /// <summary>Normalize telefonu aynı olan tüm müşteriler (aktif ve pasif).</summary>
    Task<IReadOnlyList<Musteri>> TelefonlaBulAsync(string telefonNorm, CancellationToken ct = default);

    /// <summary>Ada göre sıralı sonuç; en çok <paramref name="enCok"/> kayıt döner.</summary>
    Task<IReadOnlyList<Musteri>> AraAsync(MusteriAramaSorgusu sorgu, bool yalnizcaAktif, int enCok, CancellationToken ct = default);
}
