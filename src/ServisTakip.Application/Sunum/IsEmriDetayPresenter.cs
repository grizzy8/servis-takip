using ServisTakip.Application.Ai;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Durumlar;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Sunum;

/// <summary>
/// İş emri detay penceresinin mantığı (I2, I3, I5, I8, P3-P4, H2, O3, A1-A2): detayı, geçmişi, parça/hizmet/ödeme kalemlerini
/// gösterir; durum değiştirme, teknisyen atama, arıza tespiti ve kalem komutlarını yürütür. Kurallar <see cref="IsEmriIslemServisi"/> ve domain'dedir; burada yalnızca
/// "rolüne ve durumuna göre hangi eylemler sunulur" kararı ve görünüm koordinasyonu vardır. Görünümden gelen seçim
/// güvenilmez: yalnızca sunulan geçişler kabul edilir, ekranda kalmış alakasız girişler servise gönderilmez.
/// Komutlar çift tıklamaya karşı korunur; yükleme "son istek kazanır".
/// </summary>
public sealed class IsEmriDetayPresenter(
    IIsEmriDetayGorunumu gorunum,
    int isEmriId,
    IsEmriSorguServisi sorgu,
    IsEmriIslemServisi islem,
    ParcaKullanimServisi parcaIslem,
    HizmetKullanimServisi hizmetIslem,
    OdemeServisi odeme,
    KalemSecenekleriServisi secenekler,
    AiOneriServisi ai,
    KategoriBilgiServisi kategoriBilgi,
    KullaniciYonetimServisi kullanicilar,
    Oturum oturum,
    Action<Exception>? gunluk = null)
{
    private const string YuklenemediMesaji = "İş emri yüklenemedi; pencereyi kapatıp yeniden açın.";

    private DetayEylemleri? _eylemler;
    private int _yukleSurumu;
    private bool _mesgul;

    public async Task YukleAsync(CancellationToken ct = default)
    {
        var surum = ++_yukleSurumu;
        try
        {
            var detay = await sorgu.DetayAsync(isEmriId, oturum, ct);
            var eylemler = await EylemleriBelirleAsync(detay, ct);
            if (surum != _yukleSurumu)
            {
                return;
            }

            _eylemler = eylemler;
            gorunum.DetayiGoster(detay, eylemler, GecmisiHazirla(detay));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception hata) when (surum == _yukleSurumu)
        {
            gorunum.HataGoster(SunumHatasi.Mesajla(hata, gunluk));
        }
    }

    public Task TeknisyenAtaAsync(int teknisyenId, CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (_eylemler is null)
        {
            gorunum.HataGoster(YuklenemediMesaji);
            return;
        }

        if (_eylemler.AtanabilirTeknisyenler is null)
        {
            gorunum.HataGoster("Bu iş emrine teknisyen atayamazsınız.");
            return;
        }

        await islem.TeknisyenAtaAsync(isEmriId, teknisyenId, oturum, ct);
        await DegistiVeYenileAsync(ct);
    });

    public Task TespitKaydetAsync(CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (_eylemler is null)
        {
            gorunum.HataGoster(YuklenemediMesaji);
            return;
        }

        await islem.ArizaTespitiGirAsync(isEmriId, gorunum.ArizaTespiti, gorunum.TahminiUcret, oturum, gorunum.KilitNedeni, ct);
        await DegistiVeYenileAsync(ct);
    });

    public Task DurumDegistirAsync(CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        if (_eylemler is null)
        {
            gorunum.HataGoster(YuklenemediMesaji);
            return;
        }

        if (gorunum.SeciliGecis is not { } secim)
        {
            gorunum.HataGoster("Geçiş seçin.");
            return;
        }

        if (_eylemler.Gecisler.FirstOrDefault(g => g.Hedef == secim.Hedef) is not { } sunulan)
        {
            gorunum.HataGoster("Bu geçiş şu an yapılamaz.");
            return;
        }

        var istek = new DurumDegistirmeIstegi(
            isEmriId,
            sunulan.Hedef,
            gorunum.YoneticiNedeni,
            gorunum.TeslimSonucu,
            sunulan.MuayeneDegisebilir ? gorunum.Muayene : null); // yalnızca bu geçişlerde domain muayene değişikliğini kabul eder; neden ve sonucu domain kendisi yok sayar

        var sonuc = await islem.DurumDegistirUyarilarlaAsync(istek, oturum, ct);
        await DegistiVeYenileAsync(ct);
        if (sonuc.Uyarilar.Count > 0)
        {
            gorunum.UyariGoster(sonuc.Uyarilar);
        }
    });

    public Task ParcaEkleAsync(int parcaId, int adet, CancellationToken ct = default) =>
        KalemIslemiAsync((neden, iptal) => parcaIslem.ParcaEkleAsync(isEmriId, parcaId, adet, oturum, neden, iptal), ct);

    public Task ParcaKaldirAsync(int kullanilanParcaId, CancellationToken ct = default) =>
        KalemIslemiAsync((neden, iptal) => parcaIslem.ParcaKaldirAsync(isEmriId, kullanilanParcaId, oturum, neden, iptal), ct);

    /// <param name="ucret">Boşsa katalogdaki varsayılan ücret kullanılır (H2).</param>
    public Task HizmetEkleAsync(int hizmetKalemiId, decimal? ucret, CancellationToken ct = default) =>
        KalemIslemiAsync((neden, iptal) => hizmetIslem.HizmetEkleAsync(isEmriId, hizmetKalemiId, oturum, ucret, neden, iptal), ct);

    public Task HizmetUcretiDegistirAsync(int isEmriHizmetiId, decimal yeniUcret, CancellationToken ct = default) =>
        KalemIslemiAsync((neden, iptal) => hizmetIslem.HizmetUcretiDegistirAsync(isEmriId, isEmriHizmetiId, yeniUcret, oturum, neden, iptal), ct);

    public Task HizmetKaldirAsync(int isEmriHizmetiId, CancellationToken ct = default) =>
        KalemIslemiAsync((neden, iptal) => hizmetIslem.HizmetKaldirAsync(isEmriId, isEmriHizmetiId, oturum, neden, iptal), ct);

    public Task OdemeEkleAsync(OdemeTuru tur, OdemeYontemi yontem, decimal tutar, string? not, CancellationToken ct = default) =>
        KomutCalistirAsync(async () =>
        {
            if (_eylemler is null)
            {
                gorunum.HataGoster(YuklenemediMesaji);
                return;
            }

            // Ödeme yetkisini (Resepsiyon/Yönetici) servis kendisi denetler; ekran yalnızca düğmeyi gizler.
            await odeme.OdemeEkleAsync(isEmriId, tur, yontem, tutar, oturum, not, ct);
            await DegistiVeYenileAsync(ct);
        });

    /// <summary>Parça/hizmet komutlarının ortak akışı: yetki, kilit nedeni (yalnızca kapanmış iş emrinde işe yarar), yenileme.</summary>
    private Task KalemIslemiAsync(Func<string?, CancellationToken, Task> islem, CancellationToken ct) =>
        KomutCalistirAsync(async () =>
        {
            if (_eylemler is null)
            {
                gorunum.HataGoster(YuklenemediMesaji);
                return;
            }

            if (!_eylemler.Kalem.Duzenlenebilir)
            {
                gorunum.HataGoster("Bu iş emrinde parça ve hizmet kalemleri değiştirilemez.");
                return;
            }

            await islem(gorunum.KalemKilitNedeni, ct);
            await DegistiVeYenileAsync(ct);
        });

    /// <summary>Arıza şikayetinden AI kategori önerisi alır (A1). Sonuç ekrana yeniden yüklemeyle yansır.</summary>
    public Task AiOneriAlAsync(CancellationToken ct = default) =>
        KomutCalistirAsync(async () =>
        {
            if (_eylemler is null)
            {
                gorunum.HataGoster(YuklenemediMesaji);
                return;
            }

            if (!_eylemler.Ai.Degistirilebilir)
            {
                gorunum.HataGoster("Bu iş emri için AI önerisi alınamaz.");
                return;
            }

            if (!_eylemler.Ai.AiEtkin)
            {
                gorunum.HataGoster(ArizaSiniflandirmaServisi.KapaliMesaji);
                return;
            }

            var sonuc = await ai.OneriAlAsync(isEmriId, oturum, ct);
            await DegistiVeYenileAsync(ct);
            if (sonuc.Durum == AiSonucDurumu.Kapali && sonuc.Mesaj is { } mesaj)
            {
                gorunum.HataGoster(mesaj);
            }
        });

    /// <summary>Kullanıcının onayladığı ya da düzelttiği kategoriyi kaydeder (A2); AI kapalıyken de çalışır.</summary>
    public Task KategoriOnaylaAsync(int kategoriId, CancellationToken ct = default) =>
        KomutCalistirAsync(async () =>
        {
            if (_eylemler is null)
            {
                gorunum.HataGoster(YuklenemediMesaji);
                return;
            }

            if (!_eylemler.Ai.Degistirilebilir)
            {
                gorunum.HataGoster("Bu iş emri için kategori onaylanamaz.");
                return;
            }

            await ai.KategoriOnaylaAsync(isEmriId, kategoriId, oturum, ct);
            await DegistiVeYenileAsync(ct);
        });

    private async Task DegistiVeYenileAsync(CancellationToken ct)
    {
        gorunum.DegisiklikYapildi();
        await YukleAsync(ct);
    }

    private async Task<DetayEylemleri> EylemleriBelirleAsync(IsEmriDetayi detay, CancellationToken ct)
    {
        var rol = oturum.Rol;
        var kendiIsEmri = rol == Rol.Teknisyen && detay.TeknisyenId == oturum.KullaniciId; // başkasınınkini görmek zaten engelli
        var kilitli = IsEmriDurum.Olustur(detay.Durum).KapanisKilidiVarMi;
        var gecisler = IsEmriGecisleri.Hedefler(detay.Durum, rol).Select(g => GecisSecenegiOlustur(detay, g, rol)).ToList();

        var atanabilir = rol is Rol.Resepsiyon or Rol.Yonetici && detay.Durum != IsEmriDurumu.TeslimEdildi
            ? (await kullanicilar.AktifTeknisyenlerAsync(oturum, ct)).Select(t => new AtamaSecenegi(t.Id, t.AdSoyad)).ToList()
            : (IReadOnlyList<AtamaSecenegi>?)null;

        var tespitYetkisi = rol == Rol.Yonetici || kendiIsEmri;
        var tespit = tespitYetkisi && detay.Durum != IsEmriDurumu.Beklemede && (!kilitli || rol == Rol.Yonetici);

        var kalem = await KalemEylemleriniBelirleAsync(rol, kendiIsEmri, kilitli, ct);
        // Teknisyenin yalnızca kendi iş emrini açabilmesini servis zaten denetler; teslim edilmiş iş emri salt okunurdur.
        var aiEylemleri = new AiEylemleri(ai.Etkin, detay.Durum != IsEmriDurumu.TeslimEdildi, await kategoriBilgi.ListeleAsync(ct));
        return new DetayEylemleri(gecisler, atanabilir, tespit, rol == Rol.Yonetici && kilitli, kalem, aiEylemleri, TespitIpucuGoster: rol != Rol.Resepsiyon);
    }

    private async Task<KalemEylemleri> KalemEylemleriniBelirleAsync(Rol rol, bool kendiIsEmri, bool kilitli, CancellationToken ct)
    {
        var duzenlenebilir = rol == Rol.Yonetici || (kendiIsEmri && !kilitli);
        var odeme = rol is Rol.Resepsiyon or Rol.Yonetici;
        if (!duzenlenebilir)
        {
            return new KalemEylemleri(false, false, odeme, [], []);
        }

        var parcalar = await secenekler.ParcalarAsync(oturum, ct);
        var hizmetler = await secenekler.HizmetlerAsync(oturum, ct);
        return new KalemEylemleri(true, kilitli, odeme, parcalar, hizmetler);
    }

    private static DurumGecisSecenegi GecisSecenegiOlustur(IsEmriDetayi detay, GecisSecenegi gecis, Rol rol)
    {
        var teslim = gecis.Hedef == IsEmriDurumu.TeslimEdildi;
        var bakiyeliTeslim = teslim && rol == Rol.Yonetici && detay.Bakiye != 0m;
        var sonucKendiliginden = detay.Durum is IsEmriDurumu.Hazir or IsEmriDurumu.Onarilamadi or IsEmriDurumu.Iptal;
        var baslik = Gosterim.DurumAdi(gecis.Hedef) + (gecis.YoneticiMudahalesi ? " (yönetici müdahalesi)" : "");

        return new DurumGecisSecenegi(
            gecis.Hedef,
            baslik,
            NedenGerekli: gecis.YoneticiMudahalesi || bakiyeliTeslim,
            SonucGerekli: teslim && !sonucKendiliginden,
            MuayeneDegisebilir: gecis.Hedef is IsEmriDurumu.Iptal or IsEmriDurumu.Onarilamadi);
    }

    private static List<GecmisSatiri> GecmisiHazirla(IsEmriDetayi detay) =>
    [
        .. detay.DurumGecmisi.Select(g => new GecmisSatiri(
            Gosterim.Tarih(g.Tarih),
            (g.EskiDurum is { } eski ? Gosterim.DurumAdi(eski) : "Açıldı") + " → " + Gosterim.DurumAdi(g.YeniDurum),
            g.KullaniciAdSoyad,
            g.Neden,
            g.YoneticiMudahalesi)),
    ];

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
