using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using Serilog;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// Yeni iş emri kabul penceresi (I1, I6). Solda müşteri ve cihaz seçimi, sağda kabul bilgileri. Yalnızca
/// görünümdür; karar <see cref="IsEmriKabulPresenter"/>'dadır.
/// </summary>
public sealed class IsEmriKabulFormu : XtraForm, IIsEmriKabulGorunumu
{
    private const int AramaGecikmesiMs = 300;
    private const string OncekiYok = "(önceki iş emri yok)";

    private sealed record CihazGosterimi(int Id, string Marka, string Model, string Imei, string SeriNo);

    private readonly IsEmriKabulPresenter _presenter;
    private readonly MusteriServisi _musteriServisi;
    private readonly CihazServisi _cihazServisi;

    private readonly TextEdit _musteriArama = new();
    private readonly SimpleButton _yeniMusteri = new() { Text = "Yeni Müşteri" };
    private readonly GridControl _musteriGrid = new() { Dock = DockStyle.Fill };
    private readonly GridView _musteriGorunumu;
    private readonly GridSecimi<MusteriSatiri> _musteriSecimi;
    private readonly GridControl _cihazGrid = new() { Dock = DockStyle.Fill };
    private readonly GridView _cihazGorunumu;
    private readonly GridSecimi<CihazGosterimi> _cihazSecimi;
    private readonly SimpleButton _yeniCihaz = new() { Text = "Yeni Cihaz" };

    private readonly ComboBoxEdit _onceki = new();
    private readonly LabelControl _garanti = new() { Visible = false };
    private readonly MemoEdit _sikayet = new();
    private readonly TextEdit _aksesuar = new();
    private readonly MemoEdit _onDurum = new();
    private readonly CheckEdit _kilit = new() { Text = "Kilit / hesap onayı alındı (cihaz kilidi ya da hesap durumu müşteriyle teyit edildi)" };
    private readonly CheckEdit _veriKaybi = new() { Text = "Veri kaybı bilgilendirmesi yapıldı (onarımda cihazdaki veri silinebilir)" };
    private readonly SpinEdit _muayene = new();
    private readonly CheckEdit _muayeneAlinir = new() { Text = "Muayene ücreti alınır" };
    private readonly SimpleButton _kaydet = new() { Text = "İş Emri Aç" };
    private readonly SimpleButton _iptal = new() { Text = "İptal", DialogResult = DialogResult.Cancel };
    private readonly LayoutControl _yerlesim = new() { Dock = DockStyle.Fill };

    private readonly System.Windows.Forms.Timer _aramaZamanlayici = new() { Interval = AramaGecikmesiMs };
    private readonly List<SimpleButton> _komutDugmeleri;
    private IReadOnlyList<IsEmriListeSatiri> _oncekiler = [];
    private bool _guncelleniyor;

    public IsEmriKabulFormu(
        IsEmriAcmaServisi acma,
        MusteriServisi musteriler,
        CihazServisi cihazlar,
        IsEmriSorguServisi sorgu,
        Oturum oturum)
    {
        ArgumentNullException.ThrowIfNull(acma);
        _musteriServisi = musteriler ?? throw new ArgumentNullException(nameof(musteriler));
        _cihazServisi = cihazlar ?? throw new ArgumentNullException(nameof(cihazlar));
        _presenter = new IsEmriKabulPresenter(
            this, acma, musteriler, cihazlar, sorgu, oturum, hata => Log.Error(hata, "İş emri kabul formunda hata"));

        Text = "Yeni İş Emri";
        GorunumAyarlari.SimgeUygula(this);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        CancelButton = _iptal;

        _musteriGorunumu = GridYardimcilari.Kur(_musteriGrid, ("AdSoyad", "Ad Soyad", 200), ("Telefon", "Telefon", 120));
        _cihazGorunumu = GridYardimcilari.Kur(_cihazGrid, ("Marka", "Marka", 80), ("Model", "Model", 110), ("Imei", "IMEI", 260), ("SeriNo", "Seri No", 100));
        _musteriSecimi = new GridSecimi<MusteriSatiri>(
            _musteriGrid, _musteriGorunumu, m => m.Id, id => Olay.Calistir(() => _presenter.MusteriSecildiAsync(id), "Müşteri seçimi"));
        _cihazSecimi = new GridSecimi<CihazGosterimi>(
            _cihazGrid, _cihazGorunumu, c => c.Id, id => Olay.Calistir(() => _presenter.CihazSecildiAsync(id), "Cihaz seçimi"));

        TasarimSistemi.Ikincil(_yeniMusteri); // bu ekranın tek dolgulu düğmesi "İş Emri Aç"
        _komutDugmeleri = [_yeniMusteri, _yeniCihaz, _kaydet];
        YerlesimiKur();
        OlaylariBagla();
        Olay.DpiyeGoreBoyutla(this, 1060, 700);
        Load += (_, _) => Olay.OlcekleriUygula(this);
        Shown += (_, _) =>
        {
            Olay.Calistir(() => _presenter.YukleAsync(), "Müşteri listesi yükleme");
            _musteriArama.Focus();
        };
    }

    /// <summary>Başarılı kayıttan sonra dolu olur.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? KaydedilenId { get; private set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string MusteriAramaMetni => _musteriArama.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ArizaSikayeti => _sikayet.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? Aksesuarlar => _aksesuar.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? OnDurum => _onDurum.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool KilitHesapOnayi => _kilit.Checked;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool VeriKaybiOnayi => _veriKaybi.Checked;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public decimal MuayeneUcreti => _muayene.Value;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool MuayeneUcretiAlinir => _muayeneAlinir.Checked;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Mesgul
    {
        set
        {
            foreach (var dugme in _komutDugmeleri)
            {
                dugme.Enabled = !value;
            }

            UseWaitCursor = value;
        }
    }

    public void MusterileriGoster(IReadOnlyList<MusteriSatiri> musteriler, int? seciliId) =>
        _musteriSecimi.Goster(musteriler, seciliId);

    public void CihazlariGoster(IReadOnlyList<CihazSatiri> cihazlar, int? seciliId) =>
        _cihazSecimi.Goster(
            [.. cihazlar.Select(c => new CihazGosterimi(c.Id, c.Marka, c.Model, c.Imei ?? "-", c.SeriNo ?? "-"))],
            seciliId);

    public void OncekiIsEmirleriniGoster(IReadOnlyList<IsEmriListeSatiri> isEmirleri)
    {
        _guncelleniyor = true;
        try
        {
            _oncekiler = isEmirleri;
            _onceki.Properties.Items.Clear();
            _onceki.Properties.Items.Add(OncekiYok);
            _onceki.Properties.Items.AddRange(
                isEmirleri.Select(i => $"{i.IsEmriNo}, teslim {Gosterim.Tarih(i.TeslimTarihi)}").ToArray());
            _onceki.SelectedIndex = 0;
            _onceki.Enabled = isEmirleri.Count > 0;
        }
        finally
        {
            _guncelleniyor = false;
        }
    }

    public void GarantiGoster(string? metin)
    {
        _garanti.Visible = metin is not null;
        _garanti.Text = metin ?? string.Empty;
        _garanti.Appearance.ForeColor = metin?.StartsWith("Garanti kapsamında", StringComparison.Ordinal) == true
            ? Color.SeaGreen
            : Color.DarkOrange;
    }

    public void AramayiTemizle()
    {
        _aramaZamanlayici.Stop();
        _guncelleniyor = true;
        try
        {
            _musteriArama.Text = string.Empty;
        }
        finally
        {
            _guncelleniyor = false;
        }
    }

    public void HataGoster(string mesaj) =>
        Olay.Mesaj(this, mesaj, "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public int? MusteriFormunuAc()
    {
        using var form = new MusteriFormu(_musteriServisi);
        return Olay.Modal(() => form.ShowDialog(this)) == DialogResult.OK ? form.KaydedilenId : null;
    }

    public int? CihazFormunuAc(int musteriId)
    {
        using var form = new CihazFormu(_cihazServisi, musteriId);
        return Olay.Modal(() => form.ShowDialog(this)) == DialogResult.OK ? form.KaydedilenId : null;
    }

    public void KayitTamamlandi(int isEmriId, string isEmriNo)
    {
        KaydedilenId = isEmriId;
        DialogResult = DialogResult.OK;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _aramaZamanlayici.Dispose();
        }

        base.Dispose(disposing);
    }

    private void OlaylariBagla()
    {
        _aramaZamanlayici.Tick += (_, _) =>
        {
            _aramaZamanlayici.Stop();
            Olay.Calistir(() => _presenter.MusteriAraAsync(), "Müşteri arama");
        };
        _musteriArama.EditValueChanged += (_, _) =>
        {
            if (!_guncelleniyor)
            {
                _aramaZamanlayici.Stop();
                _aramaZamanlayici.Start();
            }
        };
        _musteriArama.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                _aramaZamanlayici.Stop();
                Olay.Calistir(() => _presenter.MusteriAraAsync(), "Müşteri arama");
            }
        };
        _onceki.SelectedIndexChanged += (_, _) =>
        {
            if (_guncelleniyor)
            {
                return;
            }

            var sira = _onceki.SelectedIndex;
            int? id = sira > 0 && sira <= _oncekiler.Count ? _oncekiler[sira - 1].Id : null;
            Olay.Calistir(() => _presenter.OncekiSecildiAsync(id), "Önceki iş emri seçimi");
        };
        _yeniMusteri.Click += (_, _) => Olay.Calistir(() => _presenter.YeniMusteriAsync(), "Yeni müşteri");
        _yeniCihaz.Click += (_, _) => Olay.Calistir(() => _presenter.YeniCihazAsync(), "Yeni cihaz");
        _kaydet.Click += (_, _) => Olay.Calistir(() => _presenter.KaydetAsync(), "İş emri kaydı");
    }

    private void YerlesimiKur()
    {
        _musteriArama.Properties.NullValuePrompt = "Müşteriyi ad ya da telefonla ara...";
        _musteriArama.Properties.NullValuePromptShowForEmptyValue = true;
        _musteriArama.Properties.MaxLength = 100;
        _onceki.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _onceki.Properties.Items.Add(OncekiYok);
        _onceki.SelectedIndex = 0;
        _onceki.Enabled = false;
        _garanti.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _garanti.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _sikayet.Properties.MaxLength = AlanSinirlari.ArizaSikayeti;
        _aksesuar.Properties.MaxLength = AlanSinirlari.Aksesuarlar;
        _onDurum.Properties.MaxLength = AlanSinirlari.OnDurum;
        _muayene.Properties.MinValue = 0;
        _muayene.Properties.MaxValue = 1_000_000;
        _muayene.Properties.Increment = 50;
        _muayene.Properties.Mask.EditMask = "n2";
        _muayene.Properties.Mask.UseMaskAsDisplayFormat = true;
        _muayene.Value = 0;

        SagPaneliKur();
        Controls.Add(_yerlesim);
        Controls.Add(SolPaneliKur());
        Controls.Add(AltPaneliKur());
    }

    private void SagPaneliKur()
    {
        _yerlesim.BeginUpdate();
        try
        {
            _yerlesim.Root.GroupBordersVisible = false;
            _yerlesim.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(12);

            Alan("Önceki iş emri (tekrar gelen cihaz)", _onceki);
            _yerlesim.AddItem(string.Empty, _garanti).TextVisible = false;
            var sikayet = Alan("Arıza şikayeti *", _sikayet);
            sikayet.SizeConstraintsType = SizeConstraintsType.Custom;
            sikayet.MinSize = new Size(0, 110);
            sikayet.MaxSize = new Size(0, 150);
            var ipucu = new LabelControl
            {
                Text = "Kişisel bilgi (telefon, IMEI, ad) yazmayın: şikayet metni yapay zekâ analizi için kullanılabilir.",
                AutoSizeMode = LabelAutoSizeMode.Vertical,
            };
            ipucu.Appearance.ForeColor = Color.DimGray;
            ipucu.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            _yerlesim.AddItem(string.Empty, ipucu).TextVisible = false;
            Alan("Aksesuarlar", _aksesuar);
            var onDurum = Alan("Cihazın ön durumu (çizik, kırık, vb.)", _onDurum);
            onDurum.SizeConstraintsType = SizeConstraintsType.Custom;
            onDurum.MinSize = new Size(0, 70);
            onDurum.MaxSize = new Size(0, 100);
            _yerlesim.AddItem(string.Empty, _kilit).TextVisible = false;
            _yerlesim.AddItem(string.Empty, _veriKaybi).TextVisible = false;
            Alan("Muayene ücreti (₺)", _muayene);
            _yerlesim.AddItem(string.Empty, _muayeneAlinir).TextVisible = false;
        }
        finally
        {
            _yerlesim.EndUpdate();
        }
    }

    private LayoutControlItem Alan(string baslik, Control kontrol)
    {
        var oge = _yerlesim.AddItem(baslik, kontrol);
        oge.TextLocation = DevExpress.Utils.Locations.Top;
        return oge;
    }

    private Control SolPaneliKur()
    {
        var kok = new PanelControl
        {
            Dock = DockStyle.Left,
            Width = 470,
            Tag = new Boyut(Genislik: 470),
            BorderStyle = BorderStyles.NoBorder,
        };

        var musteriUst = new PanelControl { Dock = DockStyle.Top, Height = 66, Tag = new Boyut(Yukseklik: 66), BorderStyle = BorderStyles.NoBorder };
        var musteriEtiketi = new LabelControl { Text = "1. Müşteri", Tag = new Boyut(X: 8, Y: 6) };
        _musteriArama.Tag = new Boyut(300, 26, 8, 30);
        _yeniMusteri.Tag = new Boyut(130, 30, 318, 28);
        musteriUst.Controls.AddRange([musteriEtiketi, _musteriArama, _yeniMusteri]);

        var musteriGridPanel = new PanelControl { Dock = DockStyle.Top, Height = 210, Tag = new Boyut(Yukseklik: 210), BorderStyle = BorderStyles.NoBorder };
        musteriGridPanel.Controls.Add(_musteriGrid);

        var cihazBaslik = new PanelControl { Dock = DockStyle.Top, Height = 34, Tag = new Boyut(Yukseklik: 34), BorderStyle = BorderStyles.NoBorder };
        cihazBaslik.Controls.Add(new LabelControl { Text = "2. Cihaz (müşterinin aktif cihazları)", Tag = new Boyut(X: 8, Y: 10) });

        var cihazAlt = new PanelControl { Dock = DockStyle.Bottom, Height = 48, Tag = new Boyut(Yukseklik: 48), BorderStyle = BorderStyles.NoBorder };
        _yeniCihaz.Tag = new Boyut(130, 32, 8, 8);
        cihazAlt.Controls.Add(_yeniCihaz);

        kok.Controls.Add(_cihazGrid);
        kok.Controls.Add(cihazAlt);
        kok.Controls.Add(cihazBaslik);
        kok.Controls.Add(musteriGridPanel);
        kok.Controls.Add(musteriUst);
        return kok;
    }

    private Control AltPaneliKur()
    {
        var panel = new PanelControl { Dock = DockStyle.Bottom, Height = 56, Tag = new Boyut(Yukseklik: 56), BorderStyle = BorderStyles.NoBorder };
        _kaydet.Tag = new Boyut(170, 36, 8, 10);
        _iptal.Tag = new Boyut(110, 36, 186, 10);
        panel.Controls.AddRange([_kaydet, _iptal]);
        return panel;
    }
}
