using ServisTakip.Application.Depolar;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.IsEmirleri;

public sealed record ParcaSecenegi(int Id, string Ad, int Stok, decimal BirimFiyat, int GarantiGun);

public sealed record HizmetSecenegi(int Id, string Ad, decimal VarsayilanUcret, int GarantiGun);

/// <summary>
/// İş emrine parça/hizmet eklerken seçilecek aktif katalog kayıtları. Katalog yönetimi (<see cref="KatalogServisi"/>)
/// yalnızca Yönetici'ye açıktır; kalem ekleyen Teknisyen yalnızca bu salt okunur listeyi görür.
/// </summary>
public sealed class KalemSecenekleriServisi(IParcaDeposu parcalar, IRepository<HizmetKalemi> hizmetler)
{
    public async Task<IReadOnlyList<ParcaSecenegi>> ParcalarAsync(Oturum yapan, CancellationToken ct = default)
    {
        KalemEkleyebilir(yapan);
        var hepsi = await parcalar.ListAsync(ct);
        return
        [
            .. hepsi.Where(p => p.Aktif)
                .OrderBy(p => p.Ad, StringComparer.CurrentCulture)
                .Select(p => new ParcaSecenegi(p.Id, p.Ad, p.StokMiktari, p.BirimFiyat, p.VarsayilanGarantiGun)),
        ];
    }

    public async Task<IReadOnlyList<HizmetSecenegi>> HizmetlerAsync(Oturum yapan, CancellationToken ct = default)
    {
        KalemEkleyebilir(yapan);
        var hepsi = await hizmetler.ListAsync(ct);
        return
        [
            .. hepsi.Where(h => h.Aktif)
                .OrderBy(h => h.Ad, StringComparer.CurrentCulture)
                .Select(h => new HizmetSecenegi(h.Id, h.Ad, h.VarsayilanUcret, h.VarsayilanGarantiGun)),
        ];
    }

    private static void KalemEkleyebilir(Oturum yapan)
    {
        ArgumentNullException.ThrowIfNull(yapan);
        if (yapan.Rol is not (Rol.Teknisyen or Rol.Yonetici))
        {
            throw new DomainKuraliException("Parça ve hizmet seçeneklerini yalnızca Teknisyen veya Yönetici görebilir.");
        }
    }
}
