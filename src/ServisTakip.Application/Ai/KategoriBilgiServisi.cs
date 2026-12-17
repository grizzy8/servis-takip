using ServisTakip.Application.Depolar;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Ai;

/// <summary>Arıza kategorisi ve kategoriden gelen sabit bilgiler (A1): tahmini süre, olası parça türleri.</summary>
public sealed record KategoriBilgisi(int Id, string Ad, int TahminiSureSaat, IReadOnlyList<string> ParcaTurleri, bool Aktif);

/// <summary>
/// Kategori listesini süre ve parça türleriyle birlikte verir. Pasif kategoriler de gelir: daha önce onaylanmış bir
/// kategorinin adı sonradan pasifleştirilse bile ekranda görünmelidir; seçenek olarak yalnızca aktifler sunulur (ekran).
/// </summary>
public sealed class KategoriBilgiServisi(
    IRepository<ArizaKategorisi> kategoriler,
    IRepository<KategoriParcaEslemesi> eslemeler)
{
    public async Task<IReadOnlyList<KategoriBilgisi>> ListeleAsync(CancellationToken ct = default)
    {
        var tum = await kategoriler.ListAsync(ct);
        var turler = (await eslemeler.ListAsync(ct))
            .GroupBy(e => e.ArizaKategorisiId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)[.. g.Select(e => e.ParcaTuru).Order(StringComparer.CurrentCultureIgnoreCase)]);

        return
        [
            .. tum.OrderBy(k => k.Ad, StringComparer.CurrentCultureIgnoreCase)
                .Select(k => new KategoriBilgisi(k.Id, k.Ad, k.TahminiSureSaat, turler.GetValueOrDefault(k.Id, []), k.Aktif)),
        ];
    }
}
