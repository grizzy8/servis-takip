using ServisTakip.Application.Hatalar;
using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Musteriler;

/// <summary>Müşteri ekleme, düzenleme ve arama (M1, M3). Pasifleştirme <c>KayitDurumServisi</c>'ndedir (M4).</summary>
public sealed class MusteriServisi(IMusteriDeposu depo)
{
    public const int EnCokSonuc = 200;

    public async Task<MusteriKayitSonucu> EkleAsync(
        string adSoyad,
        string telefon,
        string? eposta = null,
        string? not = null,
        bool tekrarTelefonuOnayla = false,
        CancellationToken ct = default)
    {
        var musteri = new Musteri(adSoyad, telefon);
        musteri.IletisimNotuGuncelle(eposta, not);

        var ayni = await depo.TelefonlaBulAsync(musteri.TelefonNorm, ct);
        if (ayni.Count > 0 && !tekrarTelefonuOnayla)
        {
            return new MusteriKayitSonucu(null, ayni);
        }

        await depo.AddAsync(musteri, ct);
        return new MusteriKayitSonucu(musteri, ayni);
    }

    public async Task<MusteriKayitSonucu> GuncelleAsync(
        int id,
        string adSoyad,
        string telefon,
        string? eposta = null,
        string? not = null,
        bool tekrarTelefonuOnayla = false,
        uint? beklenenSurum = null,
        CancellationToken ct = default)
    {
        var musteri = await depo.GetByIdAsync(id, ct)
            ?? throw new DomainKuraliException("Müşteri bulunamadı.");

        // B4: form açıldıktan sonra kayıt başkası tarafından değiştirildiyse bu düzenleme reddedilir.
        if (beklenenSurum is { } surum && musteri.Surum != surum)
        {
            throw new EszamanliCakismaException();
        }

        musteri.AdSoyadDegistir(adSoyad);
        musteri.TelefonDegistir(telefon);
        musteri.IletisimNotuGuncelle(eposta, not);

        var ayni = (await depo.TelefonlaBulAsync(musteri.TelefonNorm, ct)).Where(m => m.Id != id).ToList();
        if (ayni.Count > 0 && !tekrarTelefonuOnayla)
        {
            return new MusteriKayitSonucu(null, ayni);
        }

        await depo.UpdateAsync(musteri, ct);
        return new MusteriKayitSonucu(musteri, ayni);
    }

    public Task<Musteri?> GetirAsync(int id, CancellationToken ct = default) => depo.GetByIdAsync(id, ct);

    /// <summary>Ad ya da telefonla arar; boş sorgu tümünü (en çok <see cref="EnCokSonuc"/>) listeler.</summary>
    public Task<IReadOnlyList<Musteri>> AraAsync(string? sorgu, bool yalnizcaAktif = true, CancellationToken ct = default) =>
        depo.AraAsync(MusteriAramaSorgusu.Olustur(sorgu), yalnizcaAktif, EnCokSonuc, ct);
}
