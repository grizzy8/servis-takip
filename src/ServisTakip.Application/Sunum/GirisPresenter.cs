using ServisTakip.Application.Hatalar;
using ServisTakip.Application.Kimlik;

namespace ServisTakip.Application.Sunum;

/// <summary>
/// Giriş ekranının mantığı (K1). Boş alanı servise gitmeden reddeder, çift tıklamayı yok sayar, hatayı sade mesaja çevirir.
/// Parola hiçbir yere yazılmaz; hata durumunda alan temizlenir. Ayrıntılı hata <paramref name="gunluk"/> ile kaydedilir.
/// </summary>
public sealed class GirisPresenter(IGirisGorunumu gorunum, GirisServisi servis, Action<Exception>? gunluk = null)
{
    public const string EksikAlanMesaji = "Kullanıcı adı ve parolayı girin.";

    private bool _mesgul;

    public async Task GirisYapAsync(CancellationToken ct = default)
    {
        if (_mesgul)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(gorunum.KullaniciAdi) || string.IsNullOrEmpty(gorunum.Parola))
        {
            gorunum.HataGoster(EksikAlanMesaji);
            return;
        }

        _mesgul = true;
        gorunum.Mesgul = true;
        try
        {
            var sonuc = await servis.GirisYapAsync(gorunum.KullaniciAdi, gorunum.Parola, ct);
            if (sonuc.Oturum is { } oturum)
            {
                gorunum.GirisTamamlandi(oturum);
                return;
            }

            gorunum.HataGoster(sonuc.Mesaj ?? GirisServisi.GenelHataMesaji);
            gorunum.ParolayiTemizle();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception hata)
        {
            gunluk?.Invoke(hata);
            gorunum.HataGoster(KullaniciMesaji(hata));
            gorunum.ParolayiTemizle();
        }
        finally
        {
            _mesgul = false;
            gorunum.Mesgul = false;
        }
    }

    /// <summary>Bağlantı sorunu anlamlı mesaj alır; diğer her şey sabit mesaja iner (iç ayrıntı sızmaz).</summary>
    private static string KullaniciMesaji(Exception hata)
    {
        var baslangic = HataCevirici.CevirBaslangic(hata).KullaniciMesaji;
        return baslangic == HataCevirici.BaslangicHatasiMesaji ? HataCevirici.Cevir(hata).KullaniciMesaji : baslangic;
    }
}
