using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Sunum;

/// <summary>
/// İş emri listesi sayfasının mantığı (I4): durum/teknisyen/tarih süzgeçleri, arama, sayfalama ve yeni iş emri
/// kabulü (I1). Teknisyen yalnızca kendisine atanan iş emirlerini görür (D5): bu kısıt görünümden gelen
/// seçime bakılmadan burada uygulanır. Yükleme "son istek kazanır" kuralıyla çalışır; kabul komutu çift
/// tıklamaya karşı korunur.
/// </summary>
public sealed class IsEmriListePresenter(
    IIsEmriListeGorunumu gorunum,
    IsEmriSorguServisi isEmirleri,
    KullaniciYonetimServisi kullanicilar,
    Oturum oturum,
    Action<Exception>? gunluk = null)
{
    private int _sayfa = 1;
    private int _sayfaSayisi = 1;
    private int _surum;
    private bool _mesgul;

    private bool TeknisyenMi => oturum.Rol == Rol.Teknisyen;

    private bool KabulYapabilir => oturum.Rol is Rol.Resepsiyon or Rol.Yonetici;

    public async Task YukleAsync(CancellationToken ct = default)
    {
        try
        {
            var teknisyenler = TeknisyenMi ? null : await TeknisyenSecenekleriAsync(ct);
            gorunum.ArayuzuKur(DurumSecenekleri(), teknisyenler, KabulYapabilir);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception hata)
        {
            gorunum.HataGoster(SunumHatasi.Mesajla(hata, gunluk));
            return;
        }

        await ListeleAsync(1, null, ct);
    }

    public Task FiltreDegistiAsync(CancellationToken ct = default) => ListeleAsync(1, null, ct);

    public Task YenileAsync(CancellationToken ct = default) => ListeleAsync(_sayfa, null, ct);

    public Task SonrakiSayfaAsync(CancellationToken ct = default) =>
        _sayfa >= _sayfaSayisi ? Task.CompletedTask : ListeleAsync(_sayfa + 1, null, ct);

    public Task OncekiSayfaAsync(CancellationToken ct = default) =>
        _sayfa <= 1 ? Task.CompletedTask : ListeleAsync(_sayfa - 1, null, ct);

    public Task FiltreleriTemizleAsync(CancellationToken ct = default)
    {
        gorunum.FiltreleriSifirla();
        return ListeleAsync(1, null, ct);
    }

    public async Task YeniIsEmriAsync(CancellationToken ct = default)
    {
        if (!KabulYapabilir || _mesgul)
        {
            return;
        }

        _mesgul = true;
        gorunum.Mesgul = true;
        try
        {
            if (gorunum.KabulFormunuAc() is not { } yeniId)
            {
                return;
            }

            // Süzgeç yeni iş emrini gizleyebilir; en yeni kayıt ilk sayfanın başında, seçili görünsün.
            gorunum.FiltreleriSifirla();
            await ListeleAsync(1, yeniId, ct);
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

    /// <summary>
    /// Seçilen iş emrinin detay penceresini açar. Pencere veriyi değiştirdiyse (durum, atama, tespit) mevcut sayfa ve
    /// süzgeçle yenilenir; satır seçili kalır. Her rol açabilir: Teknisyen yalnızca kendi iş emrini listede görür,
    /// ayrıca detay sorgusu da aynı kısıtı uygular.
    /// </summary>
    public async Task DetayAcAsync(int isEmriId, CancellationToken ct = default)
    {
        if (_mesgul)
        {
            return;
        }

        _mesgul = true;
        gorunum.Mesgul = true;
        try
        {
            if (gorunum.DetayFormunuAc(isEmriId))
            {
                await ListeleAsync(_sayfa, isEmriId, ct);
            }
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

    private static IReadOnlyList<DurumSecenegi> DurumSecenekleri()
    {
        // Çoklu seçim kutusunun maddeleri: her durum ayrı işaretlenir; hiçbiri işaretli değilse süzgeç yoktur (tüm durumlar).
        return [.. Enum.GetValues<IsEmriDurumu>().Select(d => new DurumSecenegi(Gosterim.DurumAdi(d), [d]))];
    }

    private async Task<IReadOnlyList<TeknisyenSecenegi>> TeknisyenSecenekleriAsync(CancellationToken ct)
    {
        var teknisyenler = await kullanicilar.AktifTeknisyenlerAsync(oturum, ct);
        return
        [
            new("Tüm teknisyenler", null, false),
            new("Atanmamış", null, true),
            .. teknisyenler.Select(t => new TeknisyenSecenegi(t.AdSoyad, t.Id, false)),
        ];
    }

    private async Task ListeleAsync(int sayfa, int? seciliId, CancellationToken ct)
    {
        var surum = ++_surum;
        var filtre = gorunum.Filtre; // beklemeden önce al: kullanıcı süzgeci değiştirmeye devam edebilir
        try
        {
            var istek = new IsEmriListeIstegi(
                Durumlar: filtre.Durum.Durumlar,
                TeknisyenId: TeknisyenMi ? oturum.KullaniciId : filtre.Teknisyen.TeknisyenId,
                SadeceAtanmamis: !TeknisyenMi && filtre.Teknisyen.SadeceAtanmamis,
                BaslangicTarihi: filtre.Baslangic,
                BitisTarihi: filtre.Bitis,
                Arama: filtre.Arama,
                Sayfa: sayfa);

            var sonuc = await isEmirleri.ListeleAsync(istek, ct);
            if (surum != _surum)
            {
                return;
            }

            // Yenilemede kayıtlar azalmış olabilir (durum değişti, süzgeç daraldı): boş kalan sayfadan son sayfaya dön.
            if (sonuc.Satirlar.Count == 0 && sonuc.ToplamKayit > 0 && sayfa > 1)
            {
                await ListeleAsync(sonuc.SayfaSayisi, seciliId, ct);
                return;
            }

            _sayfa = sonuc.Sayfa;
            _sayfaSayisi = Math.Max(1, sonuc.SayfaSayisi);
            // Sonuç boşken hangi süzgeçlerin etkin olduğu söylenir; yoksa kullanıcı neden boş geldiğini anlayamaz.
            gorunum.BosSonucNotuAyarla(sonuc.ToplamKayit == 0 ? Gosterim.SuzgecOzeti(filtre, TeknisyenMi) : null);
            gorunum.SatirlariGoster(sonuc.Satirlar, new SayfaBilgisi(_sayfa, _sayfaSayisi, sonuc.ToplamKayit), seciliId);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception hata) when (surum == _surum)
        {
            gorunum.HataGoster(SunumHatasi.Mesajla(hata, gunluk));
        }
    }
}
