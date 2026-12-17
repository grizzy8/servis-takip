using DevExpress.XtraEditors;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Sunum;
using ServisTakip.Application.Yonetim;
using Serilog;

namespace ServisTakip.UI.Ekranlar;

/// <summary>Hizmet kalemi yönetimi sayfası (Yönetici).</summary>
public sealed class HizmetSayfasi : YonetimSayfasiTaban<HizmetYonetimSatiri>, IHizmetSayfasiGorunumu
{
    private readonly HizmetSayfasiPresenter _presenter;

    public HizmetSayfasi(KatalogServisi katalog, Oturum oturum)
        : base(
            "Hizmet Kalemleri",
            s => s.Id,
            (nameof(HizmetYonetimSatiri.Ad), "Hizmet", 260),
            (nameof(HizmetYonetimSatiri.VarsayilanUcret), "Varsayılan ücret", 130),
            (nameof(HizmetYonetimSatiri.GarantiGun), "Garanti (gün)", 100),
            (nameof(HizmetYonetimSatiri.Aktif), "Aktif", 60))
    {
        _presenter = new HizmetSayfasiPresenter(this, katalog, oturum, hata => Log.Error(hata, "Hizmet sayfasında hata"));
        Dugme("Yeni Hizmet", 130, () => _presenter.YeniHizmetAsync(), "Hizmet ekleme");
        SecimliDugme("Düzenle", 100, id => _presenter.HizmetDuzenleAsync(id), "Hizmet düzenleme");
        SecimliDugme("Pasif / Aktif", 130, id => _presenter.DurumDegistirAsync(id), "Hizmet durumu");
    }

    public void HizmetleriGoster(IReadOnlyList<HizmetYonetimSatiri> satirlar, int? seciliId) => SatirlariGoster(satirlar, seciliId);

    protected override Task YenileAsync(int? seciliId) => _presenter.YukleAsync(seciliId);

    protected override bool Pasif(HizmetYonetimSatiri satir) => !satir.Aktif;
}
