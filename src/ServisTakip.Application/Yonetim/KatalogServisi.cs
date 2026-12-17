using ServisTakip.Application.Depolar;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Yonetim;

/// <summary>
/// Parça kartı, stok girişi/düzeltmesi ve hizmet kataloğu; yalnızca Yönetici (P1-P6, H1, H3). Stok miktarı kart
/// güncellemesiyle değişmez, yalnızca stok hareketiyle (P1). Pasifleştirme açık iş emri aramaz: mevcut satırlar
/// anlık kayıttır (B3), pasif kalem yalnızca yeni seçimlerden düşer (B1).
/// </summary>
public sealed class KatalogServisi(
    IParcaDeposu parcalar, IRepository<HizmetKalemi> hizmetler, IRepository<KategoriParcaEslemesi> eslemeler, TimeProvider zaman)
{
    private const string Islem = "Parça ve hizmet kataloğu yönetimi";

    /// <summary>Yönetim ekranı için tüm parçalar (pasifler dahil), ada göre.</summary>
    public async Task<IReadOnlyList<Parca>> ParcalariListeleAsync(Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        return [.. (await parcalar.ListAsync(ct)).OrderBy(p => p.Ad, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>Yönetim ekranı için tüm hizmet kalemleri (pasifler dahil), ada göre.</summary>
    public async Task<IReadOnlyList<HizmetKalemi>> HizmetleriListeleAsync(Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        return [.. (await hizmetler.ListAsync(ct)).OrderBy(h => h.Ad, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>
    /// Parça kartında seçilebilecek mevcut türler (P1: tür serbest yazılmaz): kategori eşlemelerindeki ve mevcut parçalardaki
    /// türlerin birleşimi, büyük/küçük harf farkı aynı tür sayılır.
    /// </summary>
    public async Task<IReadOnlyList<string>> ParcaTurleriAsync(Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        var turler = (await eslemeler.ListAsync(ct)).Select(e => e.ParcaTuru)
            .Concat((await parcalar.ListAsync(ct)).Select(p => p.ParcaTuru));

        return [.. turler.GroupBy(t => t, StringComparer.CurrentCultureIgnoreCase).Select(g => g.First()).Order(StringComparer.CurrentCultureIgnoreCase)];
    }

    public async Task<Parca> ParcaEkleAsync(
        string ad, string parcaTuru, decimal birimFiyat, int kritikStokEsigi, int varsayilanGarantiGun,
        Oturum yapan, string? uyumluModelNotu = null, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        return await parcalar.AddAsync(
            new Parca(ad, parcaTuru, birimFiyat, kritikStokEsigi, varsayilanGarantiGun, uyumluModelNotu), ct);
    }

    public async Task ParcaGuncelleAsync(
        int parcaId, string ad, string parcaTuru, string? uyumluModelNotu, decimal birimFiyat, int kritikStokEsigi,
        int varsayilanGarantiGun, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        var parca = await ParcaBulAsync(parcaId, ct);

        parca.KartBilgisiGuncelle(ad, parcaTuru, uyumluModelNotu, birimFiyat, kritikStokEsigi, varsayilanGarantiGun);
        await parcalar.UpdateAsync(parca, ct);
    }

    public Task<StokHareketi> StokGirisiAsync(int parcaId, int miktar, Oturum yapan, string? not = null, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        var simdi = zaman.GetUtcNow().UtcDateTime;
        return parcalar.StokIslemiAsync(parcaId, p => p.StokGirisiYap(miktar, yapan.KullaniciId, simdi, not), ct);
    }

    public Task<StokHareketi> StokDuzeltmesiAsync(int parcaId, int fark, Oturum yapan, string? not = null, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        var simdi = zaman.GetUtcNow().UtcDateTime;
        return parcalar.StokIslemiAsync(parcaId, p => p.StokDuzeltmesiYap(fark, yapan.KullaniciId, simdi, not), ct);
    }

    public async Task ParcaPasiflestirAsync(int parcaId, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        var parca = await ParcaBulAsync(parcaId, ct);

        parca.Pasiflestir();
        await parcalar.UpdateAsync(parca, ct);
    }

    public async Task ParcaAktiflestirAsync(int parcaId, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        var parca = await ParcaBulAsync(parcaId, ct);

        parca.Aktiflestir();
        await parcalar.UpdateAsync(parca, ct);
    }

    public Task<IReadOnlyList<Parca>> KritikStoktakilerAsync(Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        return parcalar.KritikStoktakilerAsync(ct);
    }

    public async Task<HizmetKalemi> HizmetEkleAsync(
        string ad, decimal varsayilanUcret, int varsayilanGarantiGun, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        return await hizmetler.AddAsync(new HizmetKalemi(ad, varsayilanUcret, varsayilanGarantiGun), ct);
    }

    public async Task HizmetGuncelleAsync(
        int hizmetId, string ad, decimal varsayilanUcret, int varsayilanGarantiGun, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        var hizmet = await HizmetBulAsync(hizmetId, ct);

        hizmet.Guncelle(ad, varsayilanUcret, varsayilanGarantiGun);
        await hizmetler.UpdateAsync(hizmet, ct);
    }

    public async Task HizmetPasiflestirAsync(int hizmetId, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        var hizmet = await HizmetBulAsync(hizmetId, ct);

        hizmet.Pasiflestir();
        await hizmetler.UpdateAsync(hizmet, ct);
    }

    public async Task HizmetAktiflestirAsync(int hizmetId, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        var hizmet = await HizmetBulAsync(hizmetId, ct);

        hizmet.Aktiflestir();
        await hizmetler.UpdateAsync(hizmet, ct);
    }

    private async Task<Parca> ParcaBulAsync(int id, CancellationToken ct) =>
        await parcalar.GetByIdAsync(id, ct) ?? throw new DomainKuraliException("Parça bulunamadı.");

    private async Task<HizmetKalemi> HizmetBulAsync(int id, CancellationToken ct) =>
        await hizmetler.GetByIdAsync(id, ct) ?? throw new DomainKuraliException("Hizmet kalemi bulunamadı.");
}
