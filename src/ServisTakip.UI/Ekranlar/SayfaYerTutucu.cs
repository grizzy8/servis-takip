using DevExpress.XtraEditors;
using ServisTakip.Application.Sunum;

namespace ServisTakip.UI.Ekranlar;

/// <summary>Henüz yazılmamış bir sayfanın yerini tutar; ilgili adımda (E2-E7) gerçek ekranla değiştirilir.</summary>
public sealed class SayfaYerTutucu : XtraUserControl
{
    public SayfaYerTutucu(MenuOgesi oge)
    {
        ArgumentNullException.ThrowIfNull(oge);
        Dock = DockStyle.Fill;

        var baslik = new LabelControl { Text = oge.Baslik, Dock = DockStyle.Top, Padding = new Padding(24, 24, 24, 4) };
        baslik.Appearance.Font = new Font(baslik.Appearance.Font.FontFamily, 18f, FontStyle.Bold);

        var aciklama = new LabelControl
        {
            Text = "Bu ekran sonraki adımda eklenecek.",
            Dock = DockStyle.Top,
            Padding = new Padding(24, 4, 24, 0),
        };

        Controls.Add(aciklama);
        Controls.Add(baslik);
    }
}
