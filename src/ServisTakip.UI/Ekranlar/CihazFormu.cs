using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout;
using Serilog;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// Cihaz ekleme/düzenleme penceresi (C1-C3). Telefon seçiliyken IMEI alanları, bilgisayar seçiliyken donanım notu
/// görünür. Düzenlemede tür kilitlidir. Mantık <see cref="CihazFormPresenter"/>'dadır.
/// </summary>
public sealed class CihazFormu : XtraForm, ICihazFormGorunumu
{
    private readonly CihazFormPresenter _presenter;
    private readonly RadioGroup _tur = new();
    private readonly TextEdit _marka = new();
    private readonly TextEdit _model = new();
    private readonly TextEdit _imei1 = new();
    private readonly TextEdit _imei2 = new();
    private readonly TextEdit _seriNo = new();
    private readonly MemoEdit _donanimNotu = new();
    private readonly LabelControl _hataEtiketi = new();
    private readonly SimpleButton _kaydet = new() { Text = "Kaydet" };
    private readonly SimpleButton _iptal = new() { Text = "İptal", DialogResult = DialogResult.Cancel };
    private readonly LayoutControl _yerlesim = new() { Dock = DockStyle.Fill };
    private LayoutControlItem _imei1Ogesi = null!;
    private LayoutControlItem _imei2Ogesi = null!;
    private LayoutControlItem _donanimOgesi = null!;

    public CihazFormu(CihazServisi servis, int musteriId, int? cihazId = null)
    {
        ArgumentNullException.ThrowIfNull(servis);
        _presenter = new CihazFormPresenter(this, servis, musteriId, cihazId, hata => Log.Error(hata, "Cihaz formunda hata"));

        Text = cihazId is null ? "Yeni Cihaz" : "Cihazı Düzenle";
        GorunumAyarlari.SimgeUygula(this);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AcceptButton = _kaydet;
        CancelButton = _iptal;

        YerlesimiKur();
        Olay.DpiyeGoreBoyutla(this, 500, 440);
        _tur.SelectedIndexChanged += (_, _) => TureGoreAlanlariGoster();
        _kaydet.Click += (_, _) => Olay.Calistir(() => _presenter.KaydetAsync(), "Cihaz kaydı");
        Shown += (_, _) =>
        {
            Olay.Calistir(() => _presenter.YukleAsync(), "Cihaz yükleme");
            _marka.Focus();
        };
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? KaydedilenId { get; private set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CihazTuru Tur => _tur.SelectedIndex == 1 ? CihazTuru.Bilgisayar : CihazTuru.Telefon;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Marka => _marka.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Model => _model.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? Imei1 => _imei1.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? Imei2 => _imei2.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? SeriNo => _seriNo.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? DonanimNotu => _donanimNotu.Text;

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

    public void Doldur(Cihaz cihaz)
    {
        _tur.SelectedIndex = cihaz.Tur == CihazTuru.Bilgisayar ? 1 : 0;
        _tur.Enabled = false; // tür sonradan değişmez
        _marka.Text = cihaz.Marka;
        _model.Text = cihaz.Model;
        _seriNo.Text = cihaz.SeriNo;
        switch (cihaz)
        {
            case Telefon telefon:
                _imei1.Text = telefon.Imei1;
                _imei2.Text = telefon.Imei2;
                break;
            case Bilgisayar bilgisayar:
                _donanimNotu.Text = bilgisayar.DonanimNotu;
                break;
        }
    }

    public void HataGoster(string mesaj)
    {
        _hataEtiketi.Text = mesaj;
        _hataEtiketi.Visible = true;
    }

    public bool TekrarOnayiIste(IReadOnlyList<string> mevcutKayitlar)
    {
        var metin = "Aynı IMEI ya da seri numarasıyla kayıtlı başka cihaz var:\n\n" + string.Join("\n", mevcutKayitlar) +
                    "\n\nYine de kaydetmek istiyor musunuz?";
        return Olay.Mesaj(this, metin, "Aynı cihaz", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
    }

    public void KayitTamamlandi(int cihazId)
    {
        KaydedilenId = cihazId;
        DialogResult = DialogResult.OK;
    }

    private void TureGoreAlanlariGoster()
    {
        var telefon = Tur == CihazTuru.Telefon;
        _imei1Ogesi.Visibility = telefon ? DevExpress.XtraLayout.Utils.LayoutVisibility.Always : DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
        _imei2Ogesi.Visibility = _imei1Ogesi.Visibility;
        _donanimOgesi.Visibility = telefon ? DevExpress.XtraLayout.Utils.LayoutVisibility.Never : DevExpress.XtraLayout.Utils.LayoutVisibility.Always;
    }

    private void YerlesimiKur()
    {
        _tur.Properties.Items.Add(new RadioGroupItem(0, "Telefon"));
        _tur.Properties.Items.Add(new RadioGroupItem(1, "Bilgisayar"));
        _tur.Properties.Columns = 2;
        _tur.SelectedIndex = 0;
        _marka.Properties.MaxLength = AlanSinirlari.Marka;
        _model.Properties.MaxLength = AlanSinirlari.Model;
        _imei1.Properties.MaxLength = AlanSinirlari.Imei;
        _imei2.Properties.MaxLength = AlanSinirlari.Imei;
        _seriNo.Properties.MaxLength = AlanSinirlari.SeriNo;
        _donanimNotu.Properties.MaxLength = AlanSinirlari.DonanimNotu;
        _hataEtiketi.Appearance.ForeColor = Color.Firebrick;
        _hataEtiketi.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _hataEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _hataEtiketi.Visible = false;

        _yerlesim.BeginUpdate();
        try
        {
            _yerlesim.Root.GroupBordersVisible = false;
            _yerlesim.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(20);

            var turOgesi = Alan("Cihaz türü", _tur);
            turOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
            turOgesi.MinSize = new Size(0, 60);
            turOgesi.MaxSize = new Size(0, 60);
            Alan("Marka *", _marka);
            Alan("Model *", _model);
            _imei1Ogesi = Alan("IMEI 1", _imei1);
            _imei2Ogesi = Alan("IMEI 2 (çift SIM için)", _imei2);
            Alan("Seri no", _seriNo);
            _donanimOgesi = Alan("Donanım notu", _donanimNotu);
            _donanimOgesi.MinSize = new Size(0, 80);

            var hata = _yerlesim.AddItem(string.Empty, _hataEtiketi);
            hata.TextVisible = false;

            DugmeSatiri();
        }
        finally
        {
            _yerlesim.EndUpdate();
        }

        TureGoreAlanlariGoster();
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
