namespace ServisTakip.Application.Sunum;

/// <summary>
/// Yönetim sayfası presenter'larının ortak iskeleti: yazma komutları aynı anda tek tek çalışır (çift tıklama koruması)
/// ve hata yolu <see cref="SunumHatasi"/>'dır. Listeler "son istek kazanır" kuralıyla yüklenir.
/// </summary>
public abstract class YonetimPresenterTaban(IYonetimGorunumu gorunum, Action<Exception>? gunluk)
{
    private int _yukleSurumu;
    private bool _mesgul;

    protected async Task YukleKoruluAsync<T>(Func<Task<T>> getir, Action<T> goster)
    {
        var surum = ++_yukleSurumu;
        try
        {
            var veri = await getir();
            if (surum == _yukleSurumu)
            {
                goster(veri);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception hata) when (surum == _yukleSurumu)
        {
            gorunum.HataGoster(SunumHatasi.Mesajla(hata, gunluk));
        }
    }

    protected async Task KomutCalistirAsync(Func<Task> komut)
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

    protected static string Metin(object? deger) => (string?)deger ?? string.Empty;

    protected static string? BosIseNull(object? deger) => string.IsNullOrWhiteSpace((string?)deger) ? null : (string)deger!;

    protected static int Tamsayi(object? deger) => (int)deger!;

    protected static decimal Ondalik(object? deger) => (decimal)deger!;
}
