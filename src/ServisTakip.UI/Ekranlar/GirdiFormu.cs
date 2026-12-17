using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// Yönetim sayfalarının ortak girdi penceresi: <see cref="AlanTanimi"/> listesinden alanları kurar ve değerleri alan
/// sırasıyla döner (<see cref="AlanTuru"/> belgesindeki türlerle). Doğrulama burada yapılmaz; kurallar servistedir.
/// </summary>
public sealed class GirdiFormu : XtraForm
{
    private readonly List<(AlanTanimi Tanim, Control Kontrol)> _alanlar = [];
    private readonly SimpleButton _tamam = new() { Text = "Tamam", DialogResult = DialogResult.OK };
    private readonly SimpleButton _iptal = new() { Text = "Vazgeç", DialogResult = DialogResult.Cancel };
    private readonly LayoutControl _yerlesim = new() { Dock = DockStyle.Fill };

    public GirdiFormu(string baslik, IReadOnlyList<AlanTanimi> alanlar)
    {
        ArgumentNullException.ThrowIfNull(alanlar);
        Text = baslik;
        GorunumAyarlari.SimgeUygula(this);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AcceptButton = _tamam;
        CancelButton = _iptal;

        YerlesimiKur(alanlar);
        Olay.DpiyeGoreBoyutla(this, 500, 100 + alanlar.Count * 58);
        Shown += (_, _) => _alanlar.FirstOrDefault().Kontrol?.Focus();
    }

    /// <summary>Tamam'a basıldıktan sonra değerler; her alan için <see cref="AlanTuru"/> belgesindeki türde nesne.</summary>
    public IReadOnlyList<object?> Degerler => [.. _alanlar.Select(a => DegerAl(a.Tanim, a.Kontrol))];

    private static object? DegerAl(AlanTanimi tanim, Control kontrol) => tanim.Tur switch
    {
        AlanTuru.Tamsayi => (int)((SpinEdit)kontrol).Value,
        AlanTuru.Ondalik => ((SpinEdit)kontrol).Value,
        AlanTuru.Secim => ((ComboBoxEdit)kontrol).SelectedIndex,
        _ => ((TextEdit)kontrol).Text ?? string.Empty,
    };

    private static Control Olustur(AlanTanimi tanim)
    {
        switch (tanim.Tur)
        {
            case AlanTuru.CokSatirliMetin:
                return new MemoEdit { Text = tanim.Baslangic as string ?? string.Empty };
            case AlanTuru.Parola:
                var parola = new TextEdit();
                parola.Properties.PasswordChar = '●';
                return parola;
            case AlanTuru.Tamsayi:
                var tam = new SpinEdit();
                tam.Properties.IsFloatValue = false;
                tam.Properties.MinValue = -AlanSinirlari.EnCokStok;
                tam.Properties.MaxValue = AlanSinirlari.EnCokStok;
                tam.Properties.Mask.EditMask = "d";
                tam.Properties.Mask.UseMaskAsDisplayFormat = true;
                tam.Value = tanim.Baslangic is int i ? i : 0;
                return tam;
            case AlanTuru.Ondalik:
                var ondalik = new SpinEdit();
                ondalik.Properties.MinValue = 0;
                ondalik.Properties.MaxValue = AlanSinirlari.EnCokPara;
                ondalik.Properties.Increment = 50;
                ondalik.Properties.Mask.EditMask = "n2";
                ondalik.Properties.Mask.UseMaskAsDisplayFormat = true;
                ondalik.Value = tanim.Baslangic is decimal d ? d : 0m;
                return ondalik;
            case AlanTuru.Secim:
                var secim = new ComboBoxEdit();
                secim.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
                secim.Properties.Items.AddRange((tanim.Secenekler ?? []).ToArray());
                secim.SelectedIndex = tanim.Baslangic is int sira && sira >= 0 && sira < secim.Properties.Items.Count ? sira : -1;
                return secim;
            default:
                var metin = new TextEdit { Text = tanim.Baslangic as string ?? string.Empty };
                return metin;
        }
    }

    private void YerlesimiKur(IReadOnlyList<AlanTanimi> alanlar)
    {
        _yerlesim.BeginUpdate();
        try
        {
            _yerlesim.Root.GroupBordersVisible = false;
            _yerlesim.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(20);

            foreach (var tanim in alanlar)
            {
                var kontrol = Olustur(tanim);
                _alanlar.Add((tanim, kontrol));
                var oge = _yerlesim.AddItem(tanim.Etiket, kontrol);
                oge.TextLocation = DevExpress.Utils.Locations.Top;
            }

            var tamam = _yerlesim.AddItem(string.Empty, _tamam);
            var iptal = _yerlesim.AddItem(string.Empty, _iptal, tamam, InsertType.Right);
            foreach (var oge in new[] { tamam, iptal })
            {
                oge.TextVisible = false;
                oge.SizeConstraintsType = SizeConstraintsType.Custom;
                oge.MinSize = new Size(0, 34);
                oge.MaxSize = new Size(0, 34);
            }
        }
        finally
        {
            _yerlesim.EndUpdate();
        }

        Controls.Add(_yerlesim);
    }
}
