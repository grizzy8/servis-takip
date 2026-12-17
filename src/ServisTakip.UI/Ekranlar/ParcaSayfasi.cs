using System.ComponentModel;
using DevExpress.XtraEditors;
using ServisTakip.Application.Sunum;
using ServisTakip.Application.Yonetim;
using ServisTakip.Application.Kimlik;
using Serilog;

namespace ServisTakip.UI.Ekranlar;

/// <summary>Parça ve stok yönetimi sayfası (Yönetici). Kritik stoktaki parçalar kırmızı, pasifler gri gösterilir.</summary>
public sealed class ParcaSayfasi : YonetimSayfasiTaban<ParcaYonetimSatiri>, IParcaSayfasiGorunumu
{
    private readonly ParcaSayfasiPresenter _presenter;
    private readonly CheckEdit _kritik;

    public ParcaSayfasi(KatalogServisi katalog, Oturum oturum)
        : base(
            "Parça ve Stok",
            s => s.Id,
            (nameof(ParcaYonetimSatiri.Ad), "Parça", 200),
            (nameof(ParcaYonetimSatiri.Tur), "Tür", 110),
            (nameof(ParcaYonetimSatiri.UyumluNot), "Uyumlu model", 150),
            (nameof(ParcaYonetimSatiri.Stok), "Stok", 60),
            (nameof(ParcaYonetimSatiri.KritikEsik), "Kritik eşik", 80),
            (nameof(ParcaYonetimSatiri.BirimFiyat), "Birim fiyat", 100),
            (nameof(ParcaYonetimSatiri.GarantiGun), "Garanti (gün)", 90),
            (nameof(ParcaYonetimSatiri.Aktif), "Aktif", 60))
    {
        _presenter = new ParcaSayfasiPresenter(this, katalog, oturum, hata => Log.Error(hata, "Parça sayfasında hata"));
        Dugme("Yeni Parça", 130, () => _presenter.YeniParcaAsync(), "Parça ekleme");
        SecimliDugme("Düzenle", 100, id => _presenter.ParcaDuzenleAsync(id), "Parça düzenleme");
        SecimliDugme("Stok Girişi", 120, id => _presenter.StokGirisiAsync(id), "Stok girişi");
        SecimliDugme("Stok Düzeltme", 130, id => _presenter.StokDuzeltmeAsync(id), "Stok düzeltme");
        SecimliDugme("Pasif / Aktif", 130, id => _presenter.DurumDegistirAsync(id), "Parça durumu");
        _kritik = Suzgec("Yalnızca kritik stok", 170);
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool SadeceKritik => _kritik.Checked;

    public void ParcalariGoster(IReadOnlyList<ParcaYonetimSatiri> satirlar, int? seciliId) => SatirlariGoster(satirlar, seciliId);

    protected override Task YenileAsync(int? seciliId) => _presenter.YukleAsync(seciliId);

    protected override bool Pasif(ParcaYonetimSatiri satir) => !satir.Aktif;

    protected override bool Uyari(ParcaYonetimSatiri satir) => satir.Kritik;
}
