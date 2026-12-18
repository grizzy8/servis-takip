using ServisTakip.Application.Cihazlar;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Sunum;

/// <summary>
/// Cihaz formunun mantığı (C1-C4). <paramref name="cihazId"/> doluysa düzenleme, boşsa <paramref name="musteriId"/>
/// için yeni kayıttır. Düzenlemede tür, kayıtlı cihazdan alınır; görünümdeki tür değeri dikkate alınmaz (C5 ruhu: tür sabit).
/// Türe ait olmayan alanlar yok sayılır (bilgisayarda IMEI, telefonda donanım notu).
/// </summary>
public sealed class CihazFormPresenter(
    ICihazFormGorunumu gorunum,
    CihazServisi servis,
    int musteriId,
    int? cihazId = null,
    Action<Exception>? gunluk = null)
{
    private bool _mesgul;
    private CihazTuru? _duzenlenenTur;
    private uint? _yuklenenSurum;

    public async Task YukleAsync(CancellationToken ct = default)
    {
        if (cihazId is not { } id)
        {
            return;
        }

        try
        {
            var cihaz = await servis.GetirAsync(id, ct) ?? throw new DomainKuraliException("Cihaz bulunamadı.");
            _duzenlenenTur = cihaz.Tur;
            _yuklenenSurum = cihaz.Surum;
            gorunum.Doldur(cihaz);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception hata)
        {
            gorunum.HataGoster(SunumHatasi.Mesajla(hata, gunluk));
        }
    }

    public async Task KaydetAsync(CancellationToken ct = default)
    {
        if (_mesgul)
        {
            return;
        }

        _mesgul = true;
        gorunum.Mesgul = true;
        try
        {
            var sonuc = await KaydetAsync(false, ct);
            if (!sonuc.Kaydedildi)
            {
                if (!gorunum.TekrarOnayiIste([.. sonuc.TekrarEdenCihazlar.Select(Tanimla)]))
                {
                    return;
                }

                sonuc = await KaydetAsync(true, ct);
            }

            gorunum.KayitTamamlandi(sonuc.Cihaz!.Id);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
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

    private async Task<CihazKayitSonucu> KaydetAsync(bool tekrarOnayli, CancellationToken ct)
    {
        var tur = cihazId is { } duzenlenen ? await DuzenlenenTuruAsync(duzenlenen, ct) : gorunum.Tur;
        var istek = (tur, cihazId) switch
        {
            (CihazTuru.Telefon, null) => servis.TelefonEkleAsync(
                musteriId, gorunum.Marka, gorunum.Model, gorunum.Imei1, gorunum.Imei2, gorunum.SeriNo, tekrarOnayli, ct),
            (CihazTuru.Telefon, { } id) => servis.TelefonGuncelleAsync(
                id, gorunum.Marka, gorunum.Model, gorunum.Imei1, gorunum.Imei2, gorunum.SeriNo, tekrarOnayli, _yuklenenSurum, ct),
            (_, null) => servis.BilgisayarEkleAsync(
                musteriId, gorunum.Marka, gorunum.Model, gorunum.SeriNo, gorunum.DonanimNotu, tekrarOnayli, ct),
            (_, { } id) => servis.BilgisayarGuncelleAsync(
                id, gorunum.Marka, gorunum.Model, gorunum.SeriNo, gorunum.DonanimNotu, tekrarOnayli, _yuklenenSurum, ct),
        };
        return await istek;
    }

    private async Task<CihazTuru> DuzenlenenTuruAsync(int id, CancellationToken ct)
    {
        if (_duzenlenenTur is { } bilinen)
        {
            return bilinen;
        }

        var cihaz = await servis.GetirAsync(id, ct) ?? throw new DomainKuraliException("Cihaz bulunamadı.");
        _duzenlenenTur = cihaz.Tur;
        return cihaz.Tur;
    }

    private static string Tanimla(Cihaz c) =>
        $"{c.Marka} {c.Model}" + (c.SeriNo is null ? "" : $" - Seri no: {c.SeriNo}") + (c.Aktif ? "" : " (pasif)");
}
