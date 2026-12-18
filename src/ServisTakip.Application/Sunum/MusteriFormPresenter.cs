using ServisTakip.Application.Musteriler;
using ServisTakip.Domain;

namespace ServisTakip.Application.Sunum;

/// <summary>
/// Müşteri formunun mantığı (M1, M3). <paramref name="musteriId"/> doluysa düzenleme, boşsa yeni kayıttır.
/// Aynı telefon varsa kullanıcıya sorulur; reddederse hiçbir şey kaydedilmez.
/// </summary>
public sealed class MusteriFormPresenter(
    IMusteriFormGorunumu gorunum,
    MusteriServisi servis,
    int? musteriId = null,
    Action<Exception>? gunluk = null)
{
    private bool _mesgul;
    private uint? _yuklenenSurum;

    public async Task YukleAsync(CancellationToken ct = default)
    {
        if (musteriId is not { } id)
        {
            return;
        }

        try
        {
            var musteri = await servis.GetirAsync(id, ct) ?? throw new DomainKuraliException("Müşteri bulunamadı.");
            _yuklenenSurum = musteri.Surum;
            gorunum.Doldur(musteri.AdSoyad, musteri.Telefon, musteri.Eposta, musteri.Not);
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
            var sonuc = await KaydetVeyaTekrarSorAsync(false, ct);
            if (!sonuc.Kaydedildi)
            {
                if (!gorunum.TekrarOnayiIste([.. sonuc.AyniTelefonluMusteriler.Select(Tanimla)]))
                {
                    return;
                }

                sonuc = await KaydetVeyaTekrarSorAsync(true, ct);
            }

            gorunum.KayitTamamlandi(sonuc.Musteri!.Id);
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

    private Task<MusteriKayitSonucu> KaydetVeyaTekrarSorAsync(bool tekrarOnayli, CancellationToken ct) =>
        musteriId is { } id
            ? servis.GuncelleAsync(id, gorunum.AdSoyad, gorunum.Telefon, gorunum.Eposta, gorunum.Not, tekrarOnayli, _yuklenenSurum, ct)
            : servis.EkleAsync(gorunum.AdSoyad, gorunum.Telefon, gorunum.Eposta, gorunum.Not, tekrarOnayli, ct);

    private static string Tanimla(Domain.Varliklar.Musteri m) => $"{m.AdSoyad} - {m.Telefon}{(m.Aktif ? "" : " (pasif)")}";
}
