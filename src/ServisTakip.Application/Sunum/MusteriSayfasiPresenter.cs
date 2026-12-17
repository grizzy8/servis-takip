using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Sunum;

/// <summary>
/// Müşteriler sayfasının mantığı (M1-M4, C1-C4): arama + liste, müşteri kartı (cihazlar, iş emri geçmişi),
/// ekleme/düzenleme/pasifleştirme. Arama ve kart yüklemesi "son istek kazanır" kuralıyla çalışır: yavaş dönen
/// eski sonuç, daha yeni sonucun üstüne yazılmaz. Yazma komutları aynı anda tek tek çalışır (çift tıklama koruması).
/// </summary>
public sealed class MusteriSayfasiPresenter(
    IMusteriSayfasiGorunumu gorunum,
    MusteriServisi musteriler,
    CihazServisi cihazlar,
    KayitDurumServisi kayitDurumu,
    IsEmriSorguServisi isEmirleri,
    Oturum oturum,
    Action<Exception>? gunluk = null)
{
    public const int GecmisSatirSayisi = 100;

    private int? _seciliId;
    private MusteriKarti? _kart;
    private int _aramaSurumu;
    private int _kartSurumu;
    private bool _mesgul;

    public Task YukleAsync(CancellationToken ct = default) => AraAsync(ct);

    public Task AraAsync(CancellationToken ct = default) => ListeyiYenileAsync(_seciliId, kartiYenile: false, ct);

    public async Task MusteriSecildiAsync(int? musteriId, CancellationToken ct = default)
    {
        _seciliId = musteriId;
        if (musteriId is not { } id)
        {
            _kartSurumu++;
            _kart = null;
            gorunum.KartiGoster(null);
            return;
        }

        await KartiYukleAsync(id, ct);
    }

    public Task YeniMusteriAsync(CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (gorunum.MusteriFormunuAc(null) is not { } yeniId)
        {
            return;
        }

        // Aktif bir arama yeni müşteriyi gizleyebilir; seçip göstermek için aramayı sıfırla.
        gorunum.AramayiTemizle();
        await ListeyiYenileAsync(yeniId, kartiYenile: true, ct);
    });

    public Task MusteriDuzenleAsync(CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (_seciliId is not { } id || gorunum.MusteriFormunuAc(id) is null)
        {
            return;
        }

        await ListeyiYenileAsync(id, kartiYenile: true, ct);
    });

    public Task MusteriDurumDegistirAsync(CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (_kart is not { } kart)
        {
            return;
        }

        if (kart.Aktif)
        {
            if (!gorunum.OnayIste($"{kart.AdSoyad} pasifleştirilsin mi? Geçmiş kayıtlar korunur; yeni iş emrinde seçilemez."))
            {
                return;
            }

            await kayitDurumu.MusteriPasiflestirAsync(kart.Id, oturum, ct);
        }
        else
        {
            await kayitDurumu.MusteriAktiflestirAsync(kart.Id, oturum, ct);
        }

        await ListeyiYenileAsync(kart.Id, kartiYenile: true, ct);
    });

    public Task CihazEkleAsync(CancellationToken ct = default) => CihazFormuAsync(null, ct);

    public Task CihazDuzenleAsync(int cihazId, CancellationToken ct = default) => CihazFormuAsync(cihazId, ct);

    public Task CihazDurumDegistirAsync(int cihazId, CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (_kart is not { } kart || kart.Cihazlar.FirstOrDefault(c => c.Id == cihazId) is not { } cihaz)
        {
            return;
        }

        if (cihaz.Aktif)
        {
            if (!gorunum.OnayIste($"{cihaz.Marka} {cihaz.Model} pasifleştirilsin mi? Geçmiş kayıtlar korunur; yeni iş emrinde seçilemez."))
            {
                return;
            }

            await kayitDurumu.CihazPasiflestirAsync(cihazId, oturum, ct);
        }
        else
        {
            await kayitDurumu.CihazAktiflestirAsync(cihazId, oturum, ct);
        }

        await KartiYukleAsync(kart.Id, ct);
    });

    private Task CihazFormuAsync(int? cihazId, CancellationToken ct) => KomutCalistirAsync(async () =>
    {
        if (_seciliId is not { } musteriId || gorunum.CihazFormunuAc(musteriId, cihazId) is null)
        {
            return;
        }

        await KartiYukleAsync(musteriId, ct);
    });

    /// <summary>Listeyi yeniler; seçim sonuçta yoksa kartı boşaltır, seçim değiştiyse (ya da istendiyse) kartı yükler.</summary>
    private async Task ListeyiYenileAsync(int? secilecek, bool kartiYenile, CancellationToken ct)
    {
        var surum = ++_aramaSurumu;
        var sorgu = gorunum.AramaMetni; // beklemeden önce al: kullanıcı yazmaya devam edebilir
        var yalnizcaAktif = !gorunum.PasifleriGoster;
        try
        {
            var bulunan = await musteriler.AraAsync(sorgu, yalnizcaAktif, ct);
            if (surum != _aramaSurumu)
            {
                return;
            }

            var satirlar = bulunan.Select(m => new MusteriSatiri(m.Id, m.AdSoyad, m.Telefon, m.Aktif)).ToList();
            int? secili = secilecek is { } s && satirlar.Any(x => x.Id == s) ? s : null;
            gorunum.MusterileriGoster(satirlar, secili);

            if (secili is null)
            {
                if (_seciliId is not null)
                {
                    _seciliId = null;
                    _kartSurumu++;
                    _kart = null;
                    gorunum.KartiGoster(null);
                }
            }
            else if (secili != _seciliId || kartiYenile)
            {
                _seciliId = secili;
                await KartiYukleAsync(secili.Value, ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception hata) when (surum == _aramaSurumu)
        {
            gorunum.HataGoster(SunumHatasi.Mesajla(hata, gunluk));
        }
    }

    private async Task KartiYukleAsync(int musteriId, CancellationToken ct)
    {
        var surum = ++_kartSurumu;
        try
        {
            var musteri = await musteriler.GetirAsync(musteriId, ct) ?? throw new DomainKuraliException("Müşteri bulunamadı.");
            var cihazlar1 = await cihazlar.MusteriCihazlariAsync(musteriId, yalnizcaAktif: false, ct);
            var gecmis = await isEmirleri.ListeleAsync(new IsEmriListeIstegi(MusteriId: musteriId, SayfaBoyutu: GecmisSatirSayisi), ct);
            if (surum != _kartSurumu)
            {
                return;
            }

            _kart = new MusteriKarti(
                musteri.Id, musteri.AdSoyad, musteri.Telefon, musteri.Eposta, musteri.Not, musteri.Aktif,
                [.. cihazlar1.Select(CihazSatiriOlustur)],
                gecmis.Satirlar);
            gorunum.KartiGoster(_kart);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception hata) when (surum == _kartSurumu)
        {
            _kart = null;
            gorunum.HataGoster(SunumHatasi.Mesajla(hata, gunluk));
            gorunum.KartiGoster(null);
        }
    }

    private async Task KomutCalistirAsync(Func<Task> komut)
    {
        if (_mesgul)
        {
            return;
        }

        _mesgul = true;
        gorunum.Mesgul = true;
        try
        {
            await komut();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception hata)
        {
            gorunum.HataGoster(SunumHatasi.Mesajla(hata, gunluk));
        }
        finally
        {
            _mesgul = false;
            gorunum.Mesgul = false;
        }
    }

    private static CihazSatiri CihazSatiriOlustur(Cihaz c)
    {
        var imei = c is Telefon t
            ? string.Join(" / ", new[] { t.Imei1, t.Imei2 }.Where(i => i is not null))
            : null;
        return new CihazSatiri(c.Id, c.Tur, c.Marka, c.Model, string.IsNullOrEmpty(imei) ? null : imei, c.SeriNo, c.Aktif);
    }
}
