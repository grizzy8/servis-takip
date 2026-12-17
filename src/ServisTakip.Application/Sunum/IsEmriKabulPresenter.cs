using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Sunum;

/// <summary>
/// Yeni iş emri kabul penceresinin mantığı (I1, I6): müşteri ara/seç (ya da yeni ekle), müşterinin aktif cihazını
/// seç (ya da yeni ekle), isteğe bağlı önceki iş emrini garanti özetiyle bağla, kaydet. Alan kuralları ve yetki
/// <see cref="IsEmriAcmaServisi"/>'nde; burada yalnızca seçim akışı ve görünüm koordinasyonu vardır.
/// Arama "son istek kazanır"; kaydet ve form açan komutlar çift tıklamaya karşı korunur.
/// </summary>
public sealed class IsEmriKabulPresenter(
    IIsEmriKabulGorunumu gorunum,
    IsEmriAcmaServisi acma,
    MusteriServisi musteriler,
    CihazServisi cihazlar,
    IsEmriSorguServisi isEmirleri,
    Oturum oturum,
    Action<Exception>? gunluk = null)
{
    public const int OncekiSatirSayisi = 100;

    private int? _musteriId;
    private int? _cihazId;
    private int? _oncekiId;
    private int _aramaSurumu;
    private int _cihazSurumu;
    private bool _mesgul;

    public Task YukleAsync(CancellationToken ct = default) => MusteriAraAsync(ct);

    public async Task MusteriAraAsync(CancellationToken ct = default)
    {
        var surum = ++_aramaSurumu;
        var sorgu = gorunum.MusteriAramaMetni; // beklemeden önce al: kullanıcı yazmaya devam edebilir
        try
        {
            var bulunan = await musteriler.AraAsync(sorgu, yalnizcaAktif: true, ct);
            if (surum != _aramaSurumu)
            {
                return;
            }

            var satirlar = bulunan.Select(m => new MusteriSatiri(m.Id, m.AdSoyad, m.Telefon, m.Aktif)).ToList();
            var secili = _musteriId is { } s && satirlar.Any(x => x.Id == s) ? s : (int?)null;
            gorunum.MusterileriGoster(satirlar, secili);

            if (secili is null && _musteriId is not null)
            {
                await MusteriSecildiAsync(null, ct);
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

    public async Task MusteriSecildiAsync(int? musteriId, CancellationToken ct = default)
    {
        _musteriId = musteriId;
        _cihazId = null;
        _oncekiId = null;
        var surum = ++_cihazSurumu;
        if (musteriId is not { } id)
        {
            gorunum.CihazlariGoster([], null);
            SeciminiTemizle();
            return;
        }

        try
        {
            var liste = await cihazlar.MusteriCihazlariAsync(id, yalnizcaAktif: true, ct);
            if (surum != _cihazSurumu)
            {
                return;
            }

            var satirlar = liste.Select(Gosterim.CihazSatiri).ToList();
            int? tek = satirlar.Count == 1 ? satirlar[0].Id : null;
            gorunum.CihazlariGoster(satirlar, tek);
            await CihazSecildiAsync(tek, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception hata) when (surum == _cihazSurumu)
        {
            gorunum.HataGoster(SunumHatasi.Mesajla(hata, gunluk));
        }
    }

    public async Task CihazSecildiAsync(int? cihazId, CancellationToken ct = default)
    {
        _cihazId = cihazId;
        _oncekiId = null;
        SeciminiTemizle();
        if (cihazId is not { } id || _musteriId is not { } musteriId)
        {
            return;
        }

        var surum = ++_cihazSurumu;
        try
        {
            var sonuc = await isEmirleri.ListeleAsync(
                new IsEmriListeIstegi(Durumlar: [IsEmriDurumu.TeslimEdildi], MusteriId: musteriId, SayfaBoyutu: OncekiSatirSayisi), ct);
            if (surum != _cihazSurumu)
            {
                return;
            }

            gorunum.OncekiIsEmirleriniGoster([.. sonuc.Satirlar.Where(s => s.CihazId == id)]);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception hata) when (surum == _cihazSurumu)
        {
            gorunum.HataGoster(SunumHatasi.Mesajla(hata, gunluk));
        }
    }

    public async Task OncekiSecildiAsync(int? isEmriId, CancellationToken ct = default)
    {
        _oncekiId = null;
        if (isEmriId is not { } id || _cihazId is not { } cihazId)
        {
            gorunum.GarantiGoster(null);
            return;
        }

        try
        {
            var garanti = await acma.OncekiniDegerlendirAsync(cihazId, id, ct);
            _oncekiId = id;
            gorunum.GarantiGoster(Gosterim.GarantiMetni(garanti));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception hata)
        {
            gorunum.GarantiGoster(null);
            gorunum.HataGoster(SunumHatasi.Mesajla(hata, gunluk));
        }
    }

    public Task YeniMusteriAsync(CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (gorunum.MusteriFormunuAc() is not { } yeniId)
        {
            return;
        }

        // Aktif bir arama yeni müşteriyi gizleyebilir; seçip göstermek için aramayı sıfırla.
        gorunum.AramayiTemizle();
        _musteriId = yeniId;
        await MusteriAraAsync(ct);
        await MusteriSecildiAsync(yeniId, ct);
    });

    public Task YeniCihazAsync(CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (_musteriId is not { } musteriId)
        {
            gorunum.HataGoster("Önce müşteriyi seçin.");
            return;
        }

        if (gorunum.CihazFormunuAc(musteriId) is not { } yeniId)
        {
            return;
        }

        await MusteriSecildiAsync(musteriId, ct);
        var liste = await cihazlar.MusteriCihazlariAsync(musteriId, yalnizcaAktif: true, ct);
        gorunum.CihazlariGoster([.. liste.Select(Gosterim.CihazSatiri)], yeniId);
        await CihazSecildiAsync(yeniId, ct);
    });

    public Task KaydetAsync(CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (_musteriId is null)
        {
            gorunum.HataGoster("Önce müşteriyi seçin.");
            return;
        }

        if (_cihazId is not { } cihazId)
        {
            gorunum.HataGoster("Cihaz seçin.");
            return;
        }

        var sonuc = await acma.AcAsync(
            new IsEmriAcmaIstegi(
                cihazId,
                gorunum.ArizaSikayeti,
                gorunum.KilitHesapOnayi,
                gorunum.VeriKaybiOnayi,
                gorunum.MuayeneUcreti,
                gorunum.MuayeneUcretiAlinir,
                gorunum.Aksesuarlar,
                gorunum.OnDurum,
                _oncekiId),
            oturum,
            ct);

        gorunum.KayitTamamlandi(sonuc.IsEmri.Id, sonuc.IsEmri.IsEmriNo);
    });

    private void SeciminiTemizle()
    {
        gorunum.OncekiIsEmirleriniGoster([]);
        gorunum.GarantiGoster(null);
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
}
