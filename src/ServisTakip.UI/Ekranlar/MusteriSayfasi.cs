using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Serilog;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Sunum;
using ServisTakip.Application.Yonetim;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// Müşteriler ve Cihazlar sayfası (M1-M4, C1-C4): solda arama + liste, sağda müşteri kartı (bilgi, cihazlar, iş emri
/// geçmişi). Yalnızca görünümdür; tüm karar <see cref="MusteriSayfasiPresenter"/>'dadır.
/// </summary>
public sealed class MusteriSayfasi : XtraUserControl, IMusteriSayfasiGorunumu
{
    private const int AramaGecikmesiMs = 300;

    private sealed record CihazGosterimi(int Id, string Tur, string Marka, string Model, string Imei, string SeriNo, string Durum, bool Aktif);

    private sealed record IsEmriGosterimi(string IsEmriNo, string Durum, string Acilis, string Cihaz, string Toplam, string Bakiye);

    private readonly MusteriSayfasiPresenter _presenter;
    private readonly MusteriServisi _musteriServisi;
    private readonly CihazServisi _cihazServisi;

    private readonly TextEdit _arama = new();
    private readonly CheckEdit _pasifler = new() { Text = "Pasif kayıtları da göster" };
    private readonly SimpleButton _yeniMusteri = new() { Text = "Yeni Müşteri" };
    private readonly GridControl _musteriGrid = new() { Dock = DockStyle.Fill };
    private readonly GridView _musteriGorunumu;

    private readonly LabelControl _bosMesaj = new() { Text = "Soldan bir müşteri seçin ya da yeni müşteri ekleyin.", Dock = DockStyle.Fill };
    private readonly PanelControl _kartPaneli = new() { Dock = DockStyle.Fill, Visible = false, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
    private readonly LabelControl _ad = new() { Dock = DockStyle.Top };
    private readonly LabelControl _iletisim = new() { Dock = DockStyle.Top };
    private readonly LabelControl _not = new() { Dock = DockStyle.Top };
    private readonly SimpleButton _duzenle = new() { Text = "Düzenle" };
    private readonly SimpleButton _durum = new() { Text = "Pasifleştir" };

    private readonly XtraTabControl _sekmeler = new() { Dock = DockStyle.Fill };
    private readonly XtraTabPage _cihazSekmesi = new() { Text = "Cihazlar" };
    private readonly XtraTabPage _isEmriSekmesi = new() { Text = "İş Emri Geçmişi" };
    private readonly GridControl _cihazGrid = new() { Dock = DockStyle.Fill };
    private readonly GridView _cihazGorunumu;
    private readonly SimpleButton _yeniCihaz = new() { Text = "Yeni Cihaz" };
    private readonly SimpleButton _cihazDuzenle = new() { Text = "Düzenle" };
    private readonly SimpleButton _cihazDurum = new() { Text = "Pasifleştir" };
    private readonly GridControl _isEmriGrid = new() { Dock = DockStyle.Fill };
    private readonly GridView _isEmriGorunumu;

    private readonly System.Windows.Forms.Timer _aramaZamanlayici = new() { Interval = AramaGecikmesiMs };
    private readonly List<SimpleButton> _komutDugmeleri;
    private bool _guncelleniyor;
    private bool _kartAktif;
    private int? _bildirilenSeciliId;

    public MusteriSayfasi(
        MusteriServisi musteriServisi,
        CihazServisi cihazServisi,
        KayitDurumServisi kayitDurumu,
        IsEmriSorguServisi isEmirleri,
        Oturum oturum)
    {
        _musteriServisi = musteriServisi ?? throw new ArgumentNullException(nameof(musteriServisi));
        _cihazServisi = cihazServisi ?? throw new ArgumentNullException(nameof(cihazServisi));
        _presenter = new MusteriSayfasiPresenter(
            this, musteriServisi, cihazServisi, kayitDurumu, isEmirleri, oturum,
            hata => Log.Error(hata, "Müşteriler sayfasında hata"));

        Dock = DockStyle.Fill;
        _musteriGorunumu = GridKur(_musteriGrid, ("AdSoyad", "Ad Soyad", 200), ("Telefon", "Telefon", 130));
        _cihazGorunumu = GridKur(_cihazGrid, ("Tur", "Tür", 80), ("Marka", "Marka", 110), ("Model", "Model", 140), ("Imei", "IMEI", 280), ("SeriNo", "Seri No", 130), ("Durum", "Durum", 70));
        _isEmriGorunumu = GridKur(_isEmriGrid, ("IsEmriNo", "İş Emri No", 130), ("Durum", "Durum", 110), ("Acilis", "Açılış", 130), ("Cihaz", "Cihaz", 200), ("Toplam", "Toplam", 100), ("Bakiye", "Bakiye", 100));
        _isEmriGorunumu.OptionsCustomization.AllowSort = false; // metin olarak biçimli sütunlar yanıltıcı sıralanır; liste zaten yeniden eskiye

        _komutDugmeleri = [_yeniMusteri, _duzenle, _durum, _yeniCihaz, _cihazDuzenle, _cihazDurum];
        YerlesimiKur();
        OlaylariBagla();
        Load += (_, _) =>
        {
            Olay.OlcekleriUygula(this);
            Olay.Calistir(() => _presenter.YukleAsync(), "Müşteri listesi yükleme");
            _arama.Focus();
        };
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string AramaMetni => _arama.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool PasifleriGoster => _pasifler.Checked;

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
            if (!value)
            {
                _yeniCihaz.Enabled = _kartAktif;
                CihazDugmeleriniGuncelle();
            }
        }
    }

    public void MusterileriGoster(IReadOnlyList<MusteriSatiri> satirlar, int? seciliId)
    {
        _guncelleniyor = true;
        try
        {
            _musteriGrid.DataSource = satirlar.ToList();
            var handle = GridControl.InvalidRowHandle;
            for (var i = 0; seciliId is not null && i < _musteriGorunumu.DataRowCount; i++)
            {
                if (_musteriGorunumu.GetRow(i) is MusteriSatiri satir && satir.Id == seciliId)
                {
                    handle = i;
                    break;
                }
            }

            _musteriGorunumu.FocusedRowHandle = handle;
            _bildirilenSeciliId = seciliId;
            // Grid, seçim yokken de ilk satırı odaklar; yanıltmasın diye seçili görünümü yalnızca gerçek seçimde göster.
            _musteriGorunumu.OptionsSelection.EnableAppearanceFocusedRow = seciliId is not null;
        }
        finally
        {
            _guncelleniyor = false;
        }
    }

    public void KartiGoster(MusteriKarti? karti)
    {
        _kartPaneli.Visible = karti is not null;
        _bosMesaj.Visible = karti is null;
        if (karti is null)
        {
            return;
        }

        _ad.Text = karti.Aktif ? karti.AdSoyad : $"{karti.AdSoyad}  (PASİF)";
        _ad.Appearance.ForeColor = karti.Aktif ? Color.Empty : Color.Firebrick;
        _iletisim.Text = string.IsNullOrWhiteSpace(karti.Eposta) ? karti.Telefon : $"{karti.Telefon}  ·  {karti.Eposta}";
        _not.Text = string.IsNullOrWhiteSpace(karti.Not) ? string.Empty : $"Not: {karti.Not}";
        _not.Visible = _not.Text.Length > 0;
        _durum.Text = karti.Aktif ? "Pasifleştir" : "Aktifleştir";
        _kartAktif = karti.Aktif;
        _yeniCihaz.Enabled = karti.Aktif;

        _cihazSekmesi.Text = $"Cihazlar ({karti.Cihazlar.Count})";
        _cihazGrid.DataSource = karti.Cihazlar
            .Select(c => new CihazGosterimi(
                c.Id, Gosterim.CihazTuruAdi(c.Tur), c.Marka, c.Model, c.Imei ?? "-", c.SeriNo ?? "-", c.Aktif ? "Aktif" : "Pasif", c.Aktif))
            .ToList();
        CihazDugmeleriniGuncelle();

        _isEmriSekmesi.Text = $"İş Emri Geçmişi ({karti.IsEmirleri.Count})";
        _isEmriGrid.DataSource = karti.IsEmirleri
            .Select(i => new IsEmriGosterimi(
                i.IsEmriNo, Gosterim.DurumAdi(i.Durum), Gosterim.Tarih(i.AcilisTarihi), $"{i.CihazMarka} {i.CihazModel}",
                Gosterim.Para(i.Toplam), Gosterim.Para(i.Bakiye)))
            .ToList();
    }

    public void AramayiTemizle()
    {
        _aramaZamanlayici.Stop();
        _arama.EditValueChanged -= AramaDegisti;
        _arama.Text = string.Empty;
        _arama.EditValueChanged += AramaDegisti;
    }

    public void HataGoster(string mesaj) =>
        XtraMessageBox.Show(FindForm(), mesaj, "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public bool OnayIste(string soru) =>
        XtraMessageBox.Show(FindForm(), soru, "Servis Takip", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    public int? MusteriFormunuAc(int? musteriId)
    {
        using var form = new MusteriFormu(_musteriServisi, musteriId);
        return form.ShowDialog(FindForm()) == DialogResult.OK ? form.KaydedilenId : null;
    }

    public int? CihazFormunuAc(int musteriId, int? cihazId)
    {
        using var form = new CihazFormu(_cihazServisi, musteriId, cihazId);
        return form.ShowDialog(FindForm()) == DialogResult.OK ? form.KaydedilenId : null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _aramaZamanlayici.Dispose();
        }

        base.Dispose(disposing);
    }

    private static GridView GridKur(GridControl grid, params (string Alan, string Baslik, int Genislik)[] kolonlar)
    {
        var gorunum = new GridView(grid);
        grid.MainView = gorunum;
        gorunum.OptionsBehavior.Editable = false;
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.ShowIndicator = false;
        gorunum.OptionsView.ColumnAutoWidth = true;
        gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        gorunum.OptionsCustomization.AllowGroup = false;
        foreach (var (alan, baslik, genislik) in kolonlar)
        {
            // ColumnAutoWidth açıkken genişlikler oran olarak dağıtılır.
            gorunum.Columns.AddVisible(alan, baslik).Width = genislik;
        }

        return gorunum;
    }

    private void OlaylariBagla()
    {
        _aramaZamanlayici.Tick += (_, _) =>
        {
            _aramaZamanlayici.Stop();
            Olay.Calistir(() => _presenter.AraAsync(), "Müşteri arama");
        };
        _arama.EditValueChanged += AramaDegisti;
        _arama.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                _aramaZamanlayici.Stop();
                Olay.Calistir(() => _presenter.AraAsync(), "Müşteri arama");
            }
        };
        _pasifler.CheckedChanged += (_, _) => Olay.Calistir(() => _presenter.AraAsync(), "Müşteri arama");

        _musteriGorunumu.FocusedRowChanged += (_, _) => SecimiBildir();
        _musteriGorunumu.RowClick += (_, _) => SecimiBildir(); // ilk satır zaten odaklıysa FocusedRowChanged gelmez
        _musteriGorunumu.RowStyle += (_, e) =>
        {
            if (e.RowHandle >= 0 && _musteriGorunumu.GetRow(e.RowHandle) is MusteriSatiri { Aktif: false })
            {
                e.Appearance.ForeColor = Color.Gray;
            }
        };
        _cihazGorunumu.RowStyle += (_, e) =>
        {
            if (e.RowHandle >= 0 && _cihazGorunumu.GetRow(e.RowHandle) is CihazGosterimi { Aktif: false })
            {
                e.Appearance.ForeColor = Color.Gray;
            }
        };
        _cihazGorunumu.FocusedRowChanged += (_, _) => CihazDugmeleriniGuncelle();
        _cihazGorunumu.DoubleClick += (_, _) => CihazDuzenle();

        _yeniMusteri.Click += (_, _) => Olay.Calistir(() => _presenter.YeniMusteriAsync(), "Yeni müşteri");
        _duzenle.Click += (_, _) => Olay.Calistir(() => _presenter.MusteriDuzenleAsync(), "Müşteri düzenleme");
        _durum.Click += (_, _) => Olay.Calistir(() => _presenter.MusteriDurumDegistirAsync(), "Müşteri durumu");
        _yeniCihaz.Click += (_, _) => Olay.Calistir(() => _presenter.CihazEkleAsync(), "Yeni cihaz");
        _cihazDuzenle.Click += (_, _) => CihazDuzenle();
        _cihazDurum.Click += (_, _) =>
        {
            if (SeciliCihaz() is { } cihaz)
            {
                Olay.Calistir(() => _presenter.CihazDurumDegistirAsync(cihaz.Id), "Cihaz durumu");
            }
        };
    }

    /// <summary>Odaktaki satır, presenter'a en son bildirilenden farklıysa seçimi bildirir (aynı seçim iki kez yüklenmez).</summary>
    private void SecimiBildir()
    {
        if (_guncelleniyor)
        {
            return;
        }

        var id = (_musteriGorunumu.GetFocusedRow() as MusteriSatiri)?.Id;
        if (id == _bildirilenSeciliId)
        {
            return;
        }

        _bildirilenSeciliId = id;
        _musteriGorunumu.OptionsSelection.EnableAppearanceFocusedRow = id is not null;
        Olay.Calistir(() => _presenter.MusteriSecildiAsync(id), "Müşteri seçimi");
    }

    private void AramaDegisti(object? sender, EventArgs e)
    {
        _aramaZamanlayici.Stop();
        _aramaZamanlayici.Start();
    }

    private CihazGosterimi? SeciliCihaz() => _cihazGorunumu.GetFocusedRow() as CihazGosterimi;

    private void CihazDuzenle()
    {
        if (SeciliCihaz() is { } cihaz)
        {
            Olay.Calistir(() => _presenter.CihazDuzenleAsync(cihaz.Id), "Cihaz düzenleme");
        }
    }

    private void CihazDugmeleriniGuncelle()
    {
        var cihaz = SeciliCihaz();
        _cihazDuzenle.Enabled = cihaz is not null;
        _cihazDurum.Enabled = cihaz is not null;
        _cihazDurum.Text = cihaz is { Aktif: false } ? "Aktifleştir" : "Pasifleştir";
    }

    private void YerlesimiKur()
    {
        _arama.Properties.NullValuePrompt = "Ad ya da telefonla ara...";
        _arama.Properties.NullValuePromptShowForEmptyValue = true;
        _arama.Properties.MaxLength = 100;
        _ad.Appearance.Font = new Font(_ad.Appearance.Font.FontFamily, 16f, FontStyle.Bold);
        _bosMesaj.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _bosMesaj.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _bosMesaj.AutoSizeMode = LabelAutoSizeMode.None;
        _not.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _not.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

        var bolme = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            FixedPanel = SplitFixedPanel.Panel1,
            PanelVisibility = SplitPanelVisibility.Both,
        };
        var bolmeAyarlandi = false;
        bolme.SizeChanged += (_, _) =>
        {
            // Konum, bölme gerçek genişliğine kavuştuktan sonra bir kez verilir; önce verilirse sıkıştırılır.
            if (!bolmeAyarlandi && bolme.Width > Olay.Px(bolme, 900))
            {
                bolmeAyarlandi = true;
                bolme.SplitterPosition = Olay.Px(bolme, 380);
            }
        };
        bolme.Panel1.Controls.Add(SolPaneliKur());
        bolme.Panel2.Controls.Add(_bosMesaj);
        bolme.Panel2.Controls.Add(KartPaneliniKur());
        Controls.Add(bolme);
    }

    private Control SolPaneliKur()
    {
        var kok = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

        var ust = new PanelControl { Dock = DockStyle.Top, Height = 62, Tag = new Boyut(Yukseklik: 62), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        _arama.Dock = DockStyle.Top;
        _pasifler.Dock = DockStyle.Bottom;
        ust.Controls.Add(_pasifler);
        ust.Controls.Add(_arama);

        var alt = new PanelControl { Dock = DockStyle.Bottom, Height = 52, Tag = new Boyut(Yukseklik: 52), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        _yeniMusteri.Tag = new Boyut(160, 34, 8, 10);
        alt.Controls.Add(_yeniMusteri);

        kok.Controls.Add(_musteriGrid);
        kok.Controls.Add(alt);
        kok.Controls.Add(ust);
        return kok;
    }

    private Control KartPaneliniKur()
    {
        var dugmeSatiri = new PanelControl { Dock = DockStyle.Top, Height = 48, Tag = new Boyut(Yukseklik: 48), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        _duzenle.Tag = new Boyut(110, 32, 8, 8);
        _durum.Tag = new Boyut(130, 32, 126, 8);
        dugmeSatiri.Controls.Add(_duzenle);
        dugmeSatiri.Controls.Add(_durum);

        _cihazSekmesi.Controls.Add(_cihazGrid);
        _cihazSekmesi.Controls.Add(CihazDugmeSatiri());
        _isEmriSekmesi.Controls.Add(_isEmriGrid);
        _sekmeler.TabPages.AddRange([_cihazSekmesi, _isEmriSekmesi]);

        _kartPaneli.Controls.Add(_sekmeler);
        _kartPaneli.Controls.Add(dugmeSatiri);
        _kartPaneli.Controls.Add(_not);
        _kartPaneli.Controls.Add(_iletisim);
        _kartPaneli.Controls.Add(_ad);
        return _kartPaneli;
    }

    private Control CihazDugmeSatiri()
    {
        var satir = new PanelControl { Dock = DockStyle.Bottom, Height = 48, Tag = new Boyut(Yukseklik: 48), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        _yeniCihaz.Tag = new Boyut(120, 32, 8, 8);
        _cihazDuzenle.Tag = new Boyut(110, 32, 136, 8);
        _cihazDurum.Tag = new Boyut(130, 32, 254, 8);
        satir.Controls.Add(_yeniCihaz);
        satir.Controls.Add(_cihazDuzenle);
        satir.Controls.Add(_cihazDurum);
        return satir;
    }
}
