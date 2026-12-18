using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// İş emri detayındaki sekmeler: parçalar, hizmetler, ödemeler ve durum geçmişi (E5). Yalnızca görünümdür: kullanıcının
/// isteğini olay olarak yükseltir; karar ve yetki <see cref="IsEmriDetayPresenter"/>'dadır, burada yalnızca düğmeler gizlenir.
/// </summary>
public sealed class IsEmriKalemPaneli : XtraUserControl
{
    private const string Seciniz = "— seçin —";

    private sealed record ParcaGosterimi(int Id, string Ad, string Adet, string BirimFiyat, string Tutar, string Garanti);

    private sealed record HizmetGosterimi(int Id, string Ad, string Ucret, string Garanti);

    private sealed record OdemeGosterimi(string Tarih, string Tur, string Yontem, string Tutar, string Alan, string Not);

    private sealed record GecmisGosterimi(string Tarih, string Gecis, string Kullanici, string Neden);

    private readonly XtraTabControl _sekmeler = new() { Dock = DockStyle.Fill };

    private readonly PanelControl _kilitPanel = new() { Dock = DockStyle.Top, Height = 40, Tag = new Boyut(Yukseklik: 40), Visible = false, BorderStyle = BorderStyles.NoBorder };
    private readonly TextEdit _kilitNedeni = new();

    private readonly GridControl _parcaGrid = new() { Dock = DockStyle.Fill };
    private readonly GridView _parcaGorunumu;
    private readonly PanelControl _parcaIslem = new() { Dock = DockStyle.Bottom, Height = 84, Tag = new Boyut(Yukseklik: 84), BorderStyle = BorderStyles.NoBorder };
    private readonly ComboBoxEdit _parca = new();
    private readonly SpinEdit _adet = new();
    private readonly SimpleButton _parcaEkle = new() { Text = "Parça Ekle" };
    private readonly SimpleButton _parcaKaldir = new() { Text = "Seçili Parçayı Kaldır" };

    private readonly GridControl _hizmetGrid = new() { Dock = DockStyle.Fill };
    private readonly GridView _hizmetGorunumu;
    private readonly PanelControl _hizmetIslem = new() { Dock = DockStyle.Bottom, Height = 84, Tag = new Boyut(Yukseklik: 84), BorderStyle = BorderStyles.NoBorder };
    private readonly ComboBoxEdit _hizmet = new();
    private readonly SpinEdit _hizmetUcreti = new();
    private readonly SimpleButton _hizmetEkle = new() { Text = "Hizmet Ekle" };
    private readonly SimpleButton _ucretDegistir = new() { Text = "Seçili Ücreti Değiştir" };
    private readonly SimpleButton _hizmetKaldir = new() { Text = "Seçiliyi Kaldır" };

    private readonly GridControl _odemeGrid = new() { Dock = DockStyle.Fill };
    private readonly GridView _odemeGorunumu;
    private readonly PanelControl _odemeIslem = new() { Dock = DockStyle.Bottom, Height = 84, Tag = new Boyut(Yukseklik: 84), BorderStyle = BorderStyles.NoBorder };
    private readonly ComboBoxEdit _odemeTuru = new();
    private readonly ComboBoxEdit _odemeYontemi = new();
    private readonly SpinEdit _odemeTutari = new();
    private readonly TextEdit _odemeNotu = new();
    private readonly SimpleButton _odemeEkle = new() { Text = "Ödemeyi Kaydet" };

    private readonly GridControl _gecmisGrid = new() { Dock = DockStyle.Fill };

    private readonly XtraTabPage _parcaSayfasi = new() { Text = "Parçalar" };
    private readonly XtraTabPage _hizmetSayfasi = new() { Text = "Hizmetler" };
    private readonly XtraTabPage _odemeSayfasi = new() { Text = "Ödemeler" };
    private readonly XtraTabPage _gecmisSayfasi = new() { Text = "Durum geçmişi" };
    private readonly List<SimpleButton> _dugmeler;

    private IReadOnlyList<ParcaSecenegi> _parcaSecenekleri = [];
    private IReadOnlyList<HizmetSecenegi> _hizmetSecenekleri = [];

    public IsEmriKalemPaneli()
    {
        _parcaGorunumu = GridYardimcilari.Kur(_parcaGrid, ("Ad", "Parça", 150), ("Adet", "Adet", 40), ("BirimFiyat", "Birim fiyat", 80), ("Tutar", "Tutar", 80), ("Garanti", "Garanti bitişi", 90));
        _hizmetGorunumu = GridYardimcilari.Kur(_hizmetGrid, ("Ad", "Hizmet", 180), ("Ucret", "Ücret", 90), ("Garanti", "Garanti bitişi", 100));
        _odemeGorunumu = GridYardimcilari.Kur(_odemeGrid, ("Tarih", "Tarih", 100), ("Tur", "Tür", 80), ("Yontem", "Yöntem", 60), ("Tutar", "Tutar", 80), ("Alan", "Alan", 80), ("Not", "Not", 100));
        var gecmisGorunumu = GridYardimcilari.Kur(_gecmisGrid, ("Tarih", "Tarih", 110), ("Gecis", "Geçiş", 150), ("Kullanici", "Yapan", 90), ("Neden", "Neden", 130));
        gecmisGorunumu.OptionsCustomization.AllowSort = false;
        _dugmeler = [_parcaEkle, _parcaKaldir, _hizmetEkle, _ucretDegistir, _hizmetKaldir, _odemeEkle];

        Dock = DockStyle.Fill;
        AlanlariAyarla();
        SekmeleriKur();
        OlaylariBagla();
    }

    public event Action<int, int>? ParcaEkleIstendi;

    public event Action<int>? ParcaKaldirIstendi;

    public event Action<int, decimal?>? HizmetEkleIstendi;

    public event Action<int, decimal>? HizmetUcretiIstendi;

    public event Action<int>? HizmetKaldirIstendi;

    public event Action<OdemeTuru, OdemeYontemi, decimal, string?>? OdemeEkleIstendi;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? KilitNedeni => _kilitNedeni.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Mesgul
    {
        set
        {
            foreach (var dugme in _dugmeler)
            {
                dugme.Enabled = !value;
            }
        }
    }

    /// <summary>Panel dışında tanımlı bir içeriği (örn. kategori/AI) aynı sekme çubuğuna ekler.</summary>
    public void SekmeEkle(string baslik, Control icerik)
    {
        var sayfa = new XtraTabPage { Text = baslik };
        sayfa.Controls.Add(icerik);
        _sekmeler.TabPages.Add(sayfa);
    }

    public void Goster(IsEmriDetayi detay, DetayEylemleri eylemler, IReadOnlyList<GecmisSatiri> gecmis)
    {
        var kalem = eylemler.Kalem;
        _parcaSayfasi.Text = $"Parçalar ({detay.Parcalar.Count})";
        _hizmetSayfasi.Text = $"Hizmetler ({detay.Hizmetler.Count})";
        _odemeSayfasi.Text = $"Ödemeler ({detay.Odemeler.Count})";

        _parcaGrid.DataSource = detay.Parcalar
            .Select(p => new ParcaGosterimi(
                p.Id, p.Ad, p.Adet.ToString(), Gosterim.Para(p.BirimFiyat), Gosterim.Para(p.Tutar),
                Gosterim.GarantiBitisi(detay.GarantiGosterilir, p.GarantiBitis)))
            .ToList();
        _hizmetGrid.DataSource = detay.Hizmetler
            .Select(h => new HizmetGosterimi(h.Id, h.Ad, Gosterim.Para(h.Ucret), Gosterim.GarantiBitisi(detay.GarantiGosterilir, h.GarantiBitis)))
            .ToList();
        _odemeGrid.DataSource = detay.Odemeler
            .Select(o => new OdemeGosterimi(
                Gosterim.Tarih(o.Tarih), Gosterim.OdemeTuruAdi(o.Tur), Gosterim.OdemeYontemiAdi(o.Yontem),
                Gosterim.Para(o.Tutar), o.KullaniciAdSoyad, o.Not ?? string.Empty))
            .ToList();
        _gecmisGrid.DataSource = gecmis
            .Select(g => new GecmisGosterimi(g.Tarih, g.Gecis, g.Kullanici, g.YoneticiMudahalesi ? $"Müdahale: {g.Neden}" : g.Neden ?? string.Empty))
            .ToList();

        SecenekleriKur(kalem);
        _parcaIslem.Visible = kalem.Duzenlenebilir;
        _hizmetIslem.Visible = kalem.Duzenlenebilir;
        _odemeIslem.Visible = kalem.OdemeEklenebilir;
        _kilitPanel.Visible = kalem.KilitNedeniGerekli;
        _kilitNedeni.Text = string.Empty;
    }

    private void SecenekleriKur(KalemEylemleri kalem)
    {
        var parcaId = SeciliParcaSecenegi()?.Id;
        _parcaSecenekleri = kalem.Parcalar;
        _parca.Properties.Items.Clear();
        _parca.Properties.Items.Add(Seciniz);
        _parca.Properties.Items.AddRange(kalem.Parcalar
            .Select(p => $"{p.Ad}  ·  stok {p.Stok}  ·  {Gosterim.Para(p.BirimFiyat)}").ToArray());
        _parca.SelectedIndex = parcaId is { } id ? kalem.Parcalar.ToList().FindIndex(p => p.Id == id) + 1 : 0;

        var hizmetId = SeciliHizmetSecenegi()?.Id;
        _hizmetSecenekleri = kalem.Hizmetler;
        _hizmet.Properties.Items.Clear();
        _hizmet.Properties.Items.Add(Seciniz);
        _hizmet.Properties.Items.AddRange(kalem.Hizmetler
            .Select(h => $"{h.Ad}  ·  {Gosterim.Para(h.VarsayilanUcret)}").ToArray());
        _hizmet.SelectedIndex = hizmetId is { } hid ? kalem.Hizmetler.ToList().FindIndex(h => h.Id == hid) + 1 : 0;
    }

    private ParcaSecenegi? SeciliParcaSecenegi() =>
        _parca.SelectedIndex > 0 && _parca.SelectedIndex <= _parcaSecenekleri.Count ? _parcaSecenekleri[_parca.SelectedIndex - 1] : null;

    private HizmetSecenegi? SeciliHizmetSecenegi() =>
        _hizmet.SelectedIndex > 0 && _hizmet.SelectedIndex <= _hizmetSecenekleri.Count ? _hizmetSecenekleri[_hizmet.SelectedIndex - 1] : null;

    private void Uyar(string mesaj) =>
        Olay.Mesaj(FindForm(), mesaj, "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private void OlaylariBagla()
    {
        _parcaEkle.Click += (_, _) =>
        {
            if (SeciliParcaSecenegi() is not { } secenek)
            {
                Uyar("Eklenecek parçayı seçin.");
                return;
            }

            // Kutu 1'e çekmesin diye alt sınır 0'dır; sıfır ve eksi değerler burada açıkça reddedilir.
            var adet = (int)_adet.Value;
            if (adet < 1)
            {
                Uyar("Adet en az 1 olmalıdır.");
                return;
            }

            ParcaEkleIstendi?.Invoke(secenek.Id, adet);
        };
        _parcaKaldir.Click += (_, _) =>
        {
            if (_parcaGorunumu.GetFocusedRow() is not ParcaGosterimi satir)
            {
                Uyar("Kaldırılacak parça satırını seçin.");
                return;
            }

            ParcaKaldirIstendi?.Invoke(satir.Id);
        };
        _hizmetEkle.Click += (_, _) =>
        {
            if (SeciliHizmetSecenegi() is not { } secenek)
            {
                Uyar("Eklenecek hizmeti seçin.");
                return;
            }

            HizmetEkleIstendi?.Invoke(secenek.Id, _hizmetUcreti.EditValue is null or DBNull ? null : _hizmetUcreti.Value);
        };
        _ucretDegistir.Click += (_, _) =>
        {
            if (_hizmetGorunumu.GetFocusedRow() is not HizmetGosterimi satir)
            {
                Uyar("Ücreti değişecek hizmet satırını seçin.");
                return;
            }

            if (_hizmetUcreti.EditValue is null or DBNull)
            {
                Uyar("Yeni ücreti yazın.");
                return;
            }

            HizmetUcretiIstendi?.Invoke(satir.Id, _hizmetUcreti.Value);
        };
        _hizmetKaldir.Click += (_, _) =>
        {
            if (_hizmetGorunumu.GetFocusedRow() is not HizmetGosterimi satir)
            {
                Uyar("Kaldırılacak hizmet satırını seçin.");
                return;
            }

            HizmetKaldirIstendi?.Invoke(satir.Id);
        };
        _odemeEkle.Click += (_, _) =>
        {
            if (_odemeTuru.SelectedIndex < 0 || _odemeYontemi.SelectedIndex < 0)
            {
                Uyar("Ödeme türünü ve yöntemini seçin.");
                return;
            }

            var tur = Enum.GetValues<OdemeTuru>()[_odemeTuru.SelectedIndex];
            var yontem = Enum.GetValues<OdemeYontemi>()[_odemeYontemi.SelectedIndex];
            var not = string.IsNullOrWhiteSpace(_odemeNotu.Text) ? null : _odemeNotu.Text.Trim();
            OdemeEkleIstendi?.Invoke(tur, yontem, _odemeTutari.Value, not);
        };
    }

    private void AlanlariAyarla()
    {
        _adet.Properties.IsFloatValue = false;
        _adet.Properties.MinValue = 0;
        _adet.Properties.MaxValue = AlanSinirlari.EnCokStok;
        _adet.Properties.Mask.EditMask = "d";
        _adet.Properties.Mask.UseMaskAsDisplayFormat = true;
        _adet.Value = 1;

        foreach (var para in new[] { _hizmetUcreti, _odemeTutari })
        {
            para.Properties.MinValue = 0;
            para.Properties.MaxValue = AlanSinirlari.EnCokPara;
            para.Properties.Increment = 50;
            para.Properties.Mask.EditMask = "n2";
            para.Properties.Mask.UseMaskAsDisplayFormat = true;
        }

        _hizmetUcreti.Properties.AllowNullInput = DefaultBoolean.True;
        _hizmetUcreti.Properties.NullValuePrompt = "boşsa katalog ücreti";
        _hizmetUcreti.Properties.NullValuePromptShowForEmptyValue = true;
        _hizmetUcreti.EditValue = null;
        _odemeTutari.Value = 0;

        foreach (var kutu in new[] { _parca, _hizmet, _odemeTuru, _odemeYontemi })
        {
            kutu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        }

        _parca.Properties.Items.Add(Seciniz);
        _hizmet.Properties.Items.Add(Seciniz);
        _parca.SelectedIndex = 0;
        _hizmet.SelectedIndex = 0;
        _odemeTuru.Properties.Items.AddRange(Enum.GetValues<OdemeTuru>().Select(Gosterim.OdemeTuruAdi).ToArray());
        _odemeYontemi.Properties.Items.AddRange(Enum.GetValues<OdemeYontemi>().Select(Gosterim.OdemeYontemiAdi).ToArray());
        _odemeTuru.SelectedIndex = 0;
        _odemeYontemi.SelectedIndex = 0;
        _odemeNotu.Properties.MaxLength = AlanSinirlari.OdemeNotu;
        _odemeNotu.Properties.NullValuePrompt = "not (isteğe bağlı)";
        _odemeNotu.Properties.NullValuePromptShowForEmptyValue = true;
        _kilitNedeni.Properties.MaxLength = AlanSinirlari.KilitNedeni;
        _kilitNedeni.Properties.NullValuePrompt = "Kapanmış iş emrini değiştirme nedeni (zorunlu)";
        _kilitNedeni.Properties.NullValuePromptShowForEmptyValue = true;
    }

    private void SekmeleriKur()
    {
        _kilitNedeni.Tag = new Boyut(Genislik: 600, Yukseklik: 26, X: 6, Y: 8);
        _kilitPanel.Controls.Add(_kilitNedeni);

        _parca.Tag = new Boyut(430, 26, 6, 8);
        _adet.Tag = new Boyut(90, 26, 444, 8);
        _parcaEkle.Tag = new Boyut(120, 30, 6, 44);
        _parcaKaldir.Tag = new Boyut(190, 30, 134, 44);
        _parcaIslem.Controls.AddRange([_parca, _adet, _parcaEkle, _parcaKaldir]);
        _parcaSayfasi.Controls.Add(_parcaGrid);
        _parcaSayfasi.Controls.Add(_parcaIslem);

        _hizmet.Tag = new Boyut(430, 26, 6, 8);
        _hizmetUcreti.Tag = new Boyut(150, 26, 444, 8);
        _hizmetEkle.Tag = new Boyut(110, 30, 6, 44);
        _ucretDegistir.Tag = new Boyut(190, 30, 124, 44);
        _hizmetKaldir.Tag = new Boyut(140, 30, 322, 44);
        _hizmetIslem.Controls.AddRange([_hizmet, _hizmetUcreti, _hizmetEkle, _ucretDegistir, _hizmetKaldir]);
        _hizmetSayfasi.Controls.Add(_hizmetGrid);
        _hizmetSayfasi.Controls.Add(_hizmetIslem);

        _odemeTuru.Tag = new Boyut(130, 26, 6, 8);
        _odemeYontemi.Tag = new Boyut(110, 26, 144, 8);
        _odemeTutari.Tag = new Boyut(130, 26, 262, 8);
        _odemeNotu.Tag = new Boyut(190, 26, 400, 8);
        _odemeEkle.Tag = new Boyut(150, 30, 6, 44);
        _odemeIslem.Controls.AddRange([_odemeTuru, _odemeYontemi, _odemeTutari, _odemeNotu, _odemeEkle]);
        _odemeSayfasi.Controls.Add(_odemeGrid);
        _odemeSayfasi.Controls.Add(_odemeIslem);

        _gecmisSayfasi.Controls.Add(_gecmisGrid);

        _sekmeler.TabPages.AddRange([_parcaSayfasi, _hizmetSayfasi, _odemeSayfasi, _gecmisSayfasi]);
        Controls.Add(_sekmeler);
        Controls.Add(_kilitPanel);
    }
}
