using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using ServisTakip.Application.Belgeler;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// İş emri detayındaki "Belgeler" sekmesi (I7, O5): kabul fişi ve seçilen ödemenin makbuzu için önizleme/yazdırma.
/// İçerik <see cref="BelgeHazirlayici"/>'dan gelir; bu sınıf yalnızca düğmeleri ve ödeme listesini gösterir.
/// </summary>
public sealed class IsEmriBelgePaneli : XtraUserControl
{
    private sealed record OdemeGosterimi(int Id, string Tarih, string Tur, string Yontem, string Tutar);

    private readonly SimpleButton _kabulFisi = new() { Text = "Kabul Fişini Önizle / Yazdır" };
    private readonly SimpleButton _makbuz = new() { Text = "Seçili Ödemenin Makbuzu" };
    private readonly LabelControl _aciklama = new() { Text = "Makbuz için aşağıdan bir ödeme seçin.", AutoSizeMode = LabelAutoSizeMode.Vertical };
    private readonly GridControl _grid = new();
    private readonly GridView _gorunum;
    private readonly GridSecimi<OdemeGosterimi> _secim;

    private IsEmriDetayi? _detay;
    private int? _seciliOdemeId;

    public IsEmriBelgePaneli()
    {
        Dock = DockStyle.Fill;
        _gorunum = GridYardimcilari.Kur(_grid, ("Tarih", "Tarih", 110), ("Tur", "Tür", 80), ("Yontem", "Yöntem", 70), ("Tutar", "Tutar", 80));
        _secim = new GridSecimi<OdemeGosterimi>(_grid, _gorunum, o => o.Id, id => _seciliOdemeId = id);
        _aciklama.Appearance.ForeColor = Color.DimGray;

        _kabulFisi.Tag = new Boyut(260, 34, 6, 8);
        _aciklama.Tag = new Boyut(500, 24, 6, 56);
        _grid.Tag = new Boyut(560, 200, 6, 84);
        _makbuz.Tag = new Boyut(240, 34, 6, 296);
        Controls.AddRange([_kabulFisi, _aciklama, _grid, _makbuz]);

        _kabulFisi.Click += (_, _) => Belge(d => BelgeHazirlayici.KabulFisi(d));
        _makbuz.Click += (_, _) =>
        {
            if (_seciliOdemeId is not { } id)
            {
                Olay.Mesaj(FindForm(), "Önce listeden bir ödeme seçin.", "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Belge(d => BelgeHazirlayici.Makbuz(d, id));
        };
    }

    public void Goster(IsEmriDetayi detay)
    {
        _detay = detay;
        var secili = _seciliOdemeId is { } s && detay.Odemeler.Any(o => o.Id == s) ? s : (int?)null;
        _secim.Goster(
            [.. detay.Odemeler.OrderBy(o => o.Tarih).ThenBy(o => o.Id).Select(o => new OdemeGosterimi(
                o.Id, Gosterim.Tarih(o.Tarih), Gosterim.OdemeTuruAdi(o.Tur), Gosterim.OdemeYontemiAdi(o.Yontem), Gosterim.Para(o.Tutar)))],
            secili);
        _seciliOdemeId = secili;
        _makbuz.Enabled = detay.Odemeler.Count > 0;
        _aciklama.Text = detay.Odemeler.Count > 0 ? "Makbuz için aşağıdan bir ödeme seçin." : "Bu iş emrinde henüz ödeme yok; makbuz ödeme alınınca üretilir.";
    }

    private void Belge(Func<IsEmriDetayi, BelgeVerisi> uret)
    {
        if (_detay is not { } detay)
        {
            return;
        }

        try
        {
            BelgeRaporu.Onizle(uret(detay), FindForm());
        }
        catch (DomainKuraliException hata)
        {
            Olay.Mesaj(FindForm(), hata.Message, "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception hata)
        {
            Serilog.Log.Error(hata, "Belge önizleme hatası");
            Olay.Mesaj(FindForm(), "Belge oluşturulamadı. Ayrıntı günlüğe yazıldı.", "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
