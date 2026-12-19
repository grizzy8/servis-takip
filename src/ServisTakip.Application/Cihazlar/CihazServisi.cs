using ServisTakip.Application.Hatalar;
using ServisTakip.Application.Musteriler;
using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Cihazlar;

/// <summary>
/// Cihaz ekleme, düzenleme ve listeleme (C1-C4). Cihazın sahibini değiştiren bir metot bilerek yoktur (C5):
/// yeni sahip için yeni cihaz kaydı açılır. Pasifleştirme <c>KayitDurumServisi</c>'ndedir (C4).
/// </summary>
public sealed class CihazServisi(ICihazDeposu cihazlar, IMusteriDeposu musteriler)
{
    public async Task<CihazKayitSonucu> TelefonEkleAsync(
        int musteriId,
        string marka,
        string model,
        string? imei1 = null,
        string? imei2 = null,
        string? seriNo = null,
        bool tekrarOnayla = false,
        CancellationToken ct = default)
    {
        await AktifMusteriyiDogrulaAsync(musteriId, ct);
        return await EkleAsync(new Telefon(musteriId, marka, model, imei1, imei2, seriNo), tekrarOnayla, ct);
    }

    public async Task<CihazKayitSonucu> BilgisayarEkleAsync(
        int musteriId,
        string marka,
        string model,
        string? seriNo = null,
        string? donanimNotu = null,
        bool tekrarOnayla = false,
        CancellationToken ct = default)
    {
        await AktifMusteriyiDogrulaAsync(musteriId, ct);
        return await EkleAsync(new Bilgisayar(musteriId, marka, model, seriNo, donanimNotu), tekrarOnayla, ct);
    }

    public async Task<CihazKayitSonucu> TelefonGuncelleAsync(
        int id,
        string marka,
        string model,
        string? imei1,
        string? imei2,
        string? seriNo,
        bool tekrarOnayla = false,
        uint? beklenenSurum = null,
        CancellationToken ct = default)
    {
        var telefon = await TurluGetirAsync<Telefon>(id, beklenenSurum, ct);
        telefon.BilgiGuncelle(marka, model, seriNo);
        telefon.ImeiGuncelle(imei1, imei2);
        return await GuncelleAsync(telefon, tekrarOnayla, ct);
    }

    public async Task<CihazKayitSonucu> BilgisayarGuncelleAsync(
        int id,
        string marka,
        string model,
        string? seriNo,
        string? donanimNotu,
        bool tekrarOnayla = false,
        uint? beklenenSurum = null,
        CancellationToken ct = default)
    {
        var bilgisayar = await TurluGetirAsync<Bilgisayar>(id, beklenenSurum, ct);
        bilgisayar.BilgiGuncelle(marka, model, seriNo);
        bilgisayar.DonanimNotuDegistir(donanimNotu);
        return await GuncelleAsync(bilgisayar, tekrarOnayla, ct);
    }

    public Task<Cihaz?> GetirAsync(int id, CancellationToken ct = default) => cihazlar.GetByIdAsync(id, ct);

    /// <summary>Müşteri kartındaki cihaz listesi (M2).</summary>
    public Task<IReadOnlyList<Cihaz>> MusteriCihazlariAsync(int musteriId, bool yalnizcaAktif = true, CancellationToken ct = default) =>
        cihazlar.MusteriCihazlariAsync(musteriId, yalnizcaAktif, ct);

    private async Task AktifMusteriyiDogrulaAsync(int musteriId, CancellationToken ct)
    {
        var musteri = await musteriler.GetByIdAsync(musteriId, ct)
            ?? throw new DomainKuraliException("Müşteri bulunamadı.");

        if (!musteri.Aktif)
        {
            throw new DomainKuraliException("Pasif müşteriye yeni cihaz eklenemez.");
        }
    }

    private async Task<T> TurluGetirAsync<T>(int id, uint? beklenenSurum, CancellationToken ct)
        where T : Cihaz
    {
        var cihaz = await cihazlar.GetByIdAsync(id, ct)
            ?? throw new DomainKuraliException("Cihaz bulunamadı.");

        // B4: form açıldıktan sonra kayıt başkası tarafından değiştirildiyse bu düzenleme reddedilir.
        if (beklenenSurum is { } surum && cihaz.Surum != surum)
        {
            throw new EszamanliCakismaException();
        }

        return cihaz as T
            ?? throw new DomainKuraliException($"Bu cihaz {typeof(T).Name.ToLowerInvariant()} değil; tür sonradan değiştirilemez.");
    }

    private async Task<CihazKayitSonucu> EkleAsync(Cihaz cihaz, bool tekrarOnayla, CancellationToken ct)
    {
        var tekrarlar = await TekrarlariBulAsync(cihaz, ct);
        if (tekrarlar.Count > 0 && !tekrarOnayla)
        {
            return new CihazKayitSonucu(null, tekrarlar);
        }

        await cihazlar.AddAsync(cihaz, ct);
        return new CihazKayitSonucu(cihaz, tekrarlar);
    }

    private async Task<CihazKayitSonucu> GuncelleAsync(Cihaz cihaz, bool tekrarOnayla, CancellationToken ct)
    {
        var tekrarlar = await TekrarlariBulAsync(cihaz, ct);
        if (tekrarlar.Count > 0 && !tekrarOnayla)
        {
            return new CihazKayitSonucu(null, tekrarlar);
        }

        await cihazlar.UpdateAsync(cihaz, ct);
        return new CihazKayitSonucu(cihaz, tekrarlar);
    }

    private Task<IReadOnlyList<Cihaz>> TekrarlariBulAsync(Cihaz cihaz, CancellationToken ct)
    {
        var telefon = cihaz as Telefon;
        int? haric = cihaz.Id == 0 ? null : cihaz.Id;
        return cihazlar.TekrarBulAsync(telefon?.Imei1, telefon?.Imei2, cihaz.SeriNo, haric, ct);
    }
}
