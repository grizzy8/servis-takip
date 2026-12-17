using DevExpress.XtraEditors;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Sunum;
using ServisTakip.Application.Yonetim;
using Serilog;

namespace ServisTakip.UI.Ekranlar;

/// <summary>Kullanıcı yönetimi sayfası (Yönetici). Parola hiçbir yerde gösterilmez.</summary>
public sealed class KullaniciSayfasi : YonetimSayfasiTaban<KullaniciYonetimSatiri>, IKullaniciSayfasiGorunumu
{
    private readonly KullaniciSayfasiPresenter _presenter;

    public KullaniciSayfasi(KullaniciYonetimServisi servis, Oturum oturum)
        : base(
            "Kullanıcılar",
            s => s.Id,
            (nameof(KullaniciYonetimSatiri.KullaniciAdi), "Kullanıcı adı", 150),
            (nameof(KullaniciYonetimSatiri.AdSoyad), "Ad soyad", 220),
            (nameof(KullaniciYonetimSatiri.Rol), "Rol", 110),
            (nameof(KullaniciYonetimSatiri.Aktif), "Aktif", 60))
    {
        _presenter = new KullaniciSayfasiPresenter(this, servis, oturum, hata => Log.Error(hata, "Kullanıcı sayfasında hata"));
        Dugme("Yeni Kullanıcı", 140, () => _presenter.YeniKullaniciAsync(), "Kullanıcı ekleme");
        SecimliDugme("Rol Değiştir", 120, id => _presenter.RolDegistirAsync(id), "Rol değiştirme");
        SecimliDugme("Parola Sıfırla", 130, id => _presenter.ParolaSifirlaAsync(id), "Parola sıfırlama");
        SecimliDugme("Pasif / Aktif", 130, id => _presenter.DurumDegistirAsync(id), "Kullanıcı durumu");
    }

    public void KullanicilariGoster(IReadOnlyList<KullaniciYonetimSatiri> satirlar, int? seciliId) => SatirlariGoster(satirlar, seciliId);

    protected override Task YenileAsync(int? seciliId) => _presenter.YukleAsync(seciliId);

    protected override bool Pasif(KullaniciYonetimSatiri satir) => !satir.Aktif;
}
