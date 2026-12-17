using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using Serilog;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain;

namespace ServisTakip.UI.Ekranlar;

/// <summary>Müşteri ekleme/düzenleme penceresi (M1, M3). Mantık <see cref="MusteriFormPresenter"/>'dadır.</summary>
public sealed class MusteriFormu : XtraForm, IMusteriFormGorunumu
{
    private readonly MusteriFormPresenter _presenter;
    private readonly TextEdit _adSoyad = new();
    private readonly TextEdit _telefon = new();
    private readonly TextEdit _eposta = new();
    private readonly MemoEdit _not = new();
    private readonly LabelControl _hataEtiketi = new();
    private readonly SimpleButton _kaydet = new() { Text = "Kaydet" };
    private readonly SimpleButton _iptal = new() { Text = "İptal", DialogResult = DialogResult.Cancel };
    private readonly LayoutControl _yerlesim = new() { Dock = DockStyle.Fill };

    public MusteriFormu(MusteriServisi servis, int? musteriId = null)
    {
        ArgumentNullException.ThrowIfNull(servis);
        _presenter = new MusteriFormPresenter(this, servis, musteriId, hata => Log.Error(hata, "Müşteri formunda hata"));

        Text = musteriId is null ? "Yeni Müşteri" : "Müşteriyi Düzenle";
        GorunumAyarlari.SimgeUygula(this);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AcceptButton = _kaydet;
        CancelButton = _iptal;

        YerlesimiKur();
        Olay.DpiyeGoreBoyutla(this, 480, 400);
        _kaydet.Click += (_, _) => Olay.Calistir(() => _presenter.KaydetAsync(), "Müşteri kaydı");
        Shown += (_, _) =>
        {
            Olay.Calistir(() => _presenter.YukleAsync(), "Müşteri yükleme");
            _adSoyad.Focus();
        };
    }

    /// <summary>Başarılı kayıttan sonra dolu olur.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? KaydedilenId { get; private set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string AdSoyad => _adSoyad.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Telefon => _telefon.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? Eposta => _eposta.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? Not => _not.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Mesgul
    {
        set
        {
            _yerlesim.Enabled = !value;
            UseWaitCursor = value;
        }
    }

    public void Doldur(string adSoyad, string telefon, string? eposta, string? not)
    {
        _adSoyad.Text = adSoyad;
        _telefon.Text = telefon;
        _eposta.Text = eposta;
        _not.Text = not;
    }

    public void HataGoster(string mesaj)
    {
        _hataEtiketi.Text = mesaj;
        _hataEtiketi.Visible = true;
    }

    public bool TekrarOnayiIste(IReadOnlyList<string> mevcutKayitlar)
    {
        var metin = "Bu telefon numarasıyla kayıtlı başka müşteri var:\n\n" + string.Join("\n", mevcutKayitlar) +
                    "\n\nYine de kaydetmek istiyor musunuz?";
        return Olay.Mesaj(this, metin, "Aynı telefon", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
    }

    public void KayitTamamlandi(int musteriId)
    {
        KaydedilenId = musteriId;
        DialogResult = DialogResult.OK;
    }

    private void YerlesimiKur()
    {
        _adSoyad.Properties.MaxLength = AlanSinirlari.AdSoyad;
        _telefon.Properties.MaxLength = AlanSinirlari.Telefon;
        _eposta.Properties.MaxLength = AlanSinirlari.Eposta;
        _not.Properties.MaxLength = AlanSinirlari.MusteriNotu;
        _hataEtiketi.Appearance.ForeColor = Color.Firebrick;
        _hataEtiketi.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _hataEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _hataEtiketi.Visible = false;

        _yerlesim.BeginUpdate();
        try
        {
            _yerlesim.Root.GroupBordersVisible = false;
            _yerlesim.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(20);

            Alan("Ad soyad *", _adSoyad);
            Alan("Telefon *", _telefon);
            Alan("E-posta", _eposta);
            var notOgesi = Alan("Not", _not);
            notOgesi.MinSize = new Size(0, 90);

            var hata = _yerlesim.AddItem(string.Empty, _hataEtiketi);
            hata.TextVisible = false;

            DugmeSatiri();
        }
        finally
        {
            _yerlesim.EndUpdate();
        }

        Controls.Add(_yerlesim);
    }

    private LayoutControlItem Alan(string baslik, Control kontrol)
    {
        var oge = _yerlesim.AddItem(baslik, kontrol);
        oge.TextLocation = DevExpress.Utils.Locations.Top;
        return oge;
    }

    private void DugmeSatiri()
    {
        var kaydet = _yerlesim.AddItem(string.Empty, _kaydet);
        var iptal = _yerlesim.AddItem(string.Empty, _iptal, kaydet, DevExpress.XtraLayout.Utils.InsertType.Right);
        foreach (var oge in new[] { kaydet, iptal })
        {
            oge.TextVisible = false;
            oge.SizeConstraintsType = SizeConstraintsType.Custom;
            oge.MinSize = new Size(0, 34);
            oge.MaxSize = new Size(0, 34);
        }
    }
}
