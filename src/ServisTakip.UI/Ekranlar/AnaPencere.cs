using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain.Enums;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// Ana pencere: üstte kullanıcı bilgisi ve çıkış, solda role göre menü, ortada seçilen sayfa. Yalnızca görünümdür;
/// hangi menünün görüneceğine ve sayfaya girilip girilmeyeceğine <see cref="AnaPencerePresenter"/> karar verir.
/// Çıkış <see cref="DialogResult.Retry"/> ile kapanır (giriş ekranına dön); pencereyi kapatmak uygulamayı bitirir.
/// Menü sabit (genişliği bölücüyle ayarlanır) ya da gizli olabilir; gizliyken sol kenardaki tutamağın üzerine gelince
/// içeriğin üstünde geçici açılır, fare menüden çıkınca ya da bir öğe seçilince kapanır.
/// </summary>
public sealed class AnaPencere : XtraForm, IAnaPencereGorunumu
{
    private const string Baslik = "Servis İş Emri Takibi";

    private readonly AnaPencerePresenter _presenter;
    private readonly Oturum _oturum;
    private readonly ISayfaUreticisi _sayfalar;
    private readonly AccordionControl _menu = new() { Dock = DockStyle.Left, Width = 280, Tag = new Boyut(Genislik: 280) };
    private readonly SplitterControl _bolucu = new() { Dock = DockStyle.Left, MinSize = 150, MinExtra = 400, Tag = new Boyut(Genislik: 6) };
    private readonly Panel _tutamak = new() { Dock = DockStyle.Left, Width = 18, Visible = false, Cursor = Cursors.Hand, BackColor = Color.FromArgb(205, 218, 234), Tag = new Boyut(Genislik: 18) };
    private readonly PanelControl _ust = new() { Dock = DockStyle.Top, Height = 48, Tag = new Boyut(Yukseklik: 48) };
    private readonly SimpleButton _menuDugmesi = new() { Text = "☰", ToolTip = "Menüyü sabitle / gizle", Tag = new Boyut(40, 30, X: 8, Y: 9) };
    private readonly System.Windows.Forms.Timer _kapatmaSayaci = new() { Interval = 250 };
    private bool _menuSabit = true;
    private bool _menuGecici;
    private int _menuGenisligi;
    private readonly PanelControl _icerik = new() { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
    private readonly LabelControl _kullaniciEtiketi = new();
    private readonly SimpleButton _cikisDugmesi = new() { Text = "Çıkış" };

    public AnaPencere(Oturum oturum, ISayfaUreticisi sayfalar)
    {
        _sayfalar = sayfalar ?? throw new ArgumentNullException(nameof(sayfalar));
        _oturum = oturum ?? throw new ArgumentNullException(nameof(oturum));
        _presenter = new AnaPencerePresenter(this, oturum);

        Text = Baslik;
        GorunumAyarlari.SimgeUygula(this);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 640);
        WindowState = FormWindowState.Maximized;

        _menu.Appearance.Item.Normal.TextOptions.WordWrap = DevExpress.Utils.WordWrap.NoWrap;
        _menu.Appearance.Item.Hovered.TextOptions.WordWrap = DevExpress.Utils.WordWrap.NoWrap;
        _menu.Appearance.Item.Pressed.TextOptions.WordWrap = DevExpress.Utils.WordWrap.NoWrap;
        YerlesimiKur();
        _menu.ElementClick += (_, e) =>
        {
            if (e.Element?.Tag is MenuOgesi oge)
            {
                _presenter.MenuSecildi(oge.Kod);
                GeciciMenuyuKapat();
            }
        };
        _cikisDugmesi.Click += (_, _) => CikisOnayiIste();
        _menuDugmesi.AllowFocus = false; // tıklayınca kalın odak çerçevesi kalmasın
        _menuDugmesi.Click += (_, _) => MenuyuSabitle(!_menuSabit);
        _tutamak.MouseEnter += (_, _) => GeciciMenuyuAc();
        _kapatmaSayaci.Tick += (_, _) => GeciciMenuKapatmayiDene();
        FormClosed += (_, _) => _kapatmaSayaci.Dispose();
        Load += (_, _) => Olay.OlcekleriUygula(this);
        Shown += (_, _) => _presenter.Baslat();
    }

    public void KullaniciBilgisiGoster(string adSoyad, Rol rol) => _kullaniciEtiketi.Text = $"{adSoyad}  ({RolAdi(rol)})";

    public void MenuyuKur(IReadOnlyList<MenuOgesi> ogeler)
    {
        _menu.BeginUpdate();
        try
        {
            _menu.Elements.Clear();
            foreach (var oge in ogeler)
            {
                _menu.Elements.Add(new AccordionControlElement(ElementStyle.Item) { Text = oge.Baslik, Tag = oge });
            }
        }
        finally
        {
            _menu.EndUpdate();
        }
    }

    public void SayfaGoster(MenuOgesi oge)
    {
        var yeni = _sayfalar.Uret(oge, _oturum);
        yeni.Dock = DockStyle.Fill;

        var eskiler = _icerik.Controls.Cast<Control>().ToList();
        _icerik.Controls.Clear();
        _icerik.Controls.Add(yeni);
        foreach (var eski in eskiler)
        {
            eski.Dispose();
        }

        Text = $"{Baslik} - {oge.Baslik}";
        var secili = _menu.Elements.FirstOrDefault(e => e.Tag is MenuOgesi m && m.Kod == oge.Kod);
        if (secili is not null)
        {
            _menu.SelectedElement = secili;
        }
    }

    public void UyariGoster(string mesaj) => Olay.Mesaj(this, mesaj, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public void OturumuKapat() => DialogResult = DialogResult.Retry;

    private void CikisOnayiIste()
    {
        var cevap = Olay.Mesaj(this, "Oturumu kapatmak istiyor musunuz?", Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (cevap == DialogResult.Yes)
        {
            _presenter.CikisIstendi();
        }
    }

    private void YerlesimiKur()
    {
        var ust = _ust;
        _kullaniciEtiketi.Tag = new Boyut(X: 56, Y: 15);
        _cikisDugmesi.Tag = new Boyut(96, 30, Y: 9);
        _cikisDugmesi.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        ust.Resize += (_, _) => _cikisDugmesi.Left = ust.ClientSize.Width - _cikisDugmesi.Width - Olay.Px(ust, 16);
        ust.Controls.Add(_menuDugmesi);
        ust.Controls.Add(_kullaniciEtiketi);
        ust.Controls.Add(_cikisDugmesi);

        _tutamak.Controls.Add(new LabelControl { Text = "›", Dock = DockStyle.Top, Appearance = { Font = new Font("Segoe UI", 14F, FontStyle.Bold), BackColor = Color.Transparent, TextOptions = { HAlignment = DevExpress.Utils.HorzAlignment.Center } }, Cursor = Cursors.Hand });

        // Yerleştirme sırası önemli: en son eklenen önce yerleşir (üst şerit, menü/tutamak, bölücü, en son içerik).
        Controls.Add(_icerik);
        Controls.Add(_bolucu);
        Controls.Add(_tutamak);
        Controls.Add(_menu);
        Controls.Add(ust);
    }

    /// <summary>Sabitken menü sola yaslı ve bölücüyle yeniden boyutlanır; sabit değilken gizlenir, yerine ince bir tutamak kalır.</summary>
    private void MenuyuSabitle(bool sabit)
    {
        if (sabit == _menuSabit)
        {
            return;
        }

        SuspendLayout();
        try
        {
            _menuSabit = sabit;
            if (sabit)
            {
                _kapatmaSayaci.Stop();
                _menuGecici = false;
                _menu.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
                _menu.Dock = DockStyle.Left;
                _menu.Width = _menuGenisligi > 0 ? _menuGenisligi : _menu.Width;
                _menu.Visible = _bolucu.Visible = true;
                _tutamak.Visible = false;
                // Geçici açılışta öne alınan menü, yerleşim sırasını bozmasın.
                _menu.SendToBack();
                _ust.SendToBack();
            }
            else
            {
                _menuGenisligi = _menu.Width;
                _menu.Visible = _bolucu.Visible = false;
                _tutamak.Visible = true;
            }
        }
        finally
        {
            ResumeLayout(true);
        }
    }

    private void GeciciMenuyuAc()
    {
        if (_menuSabit || _menuGecici)
        {
            return;
        }

        _menuGecici = true;
        _menu.Dock = DockStyle.None;
        _menu.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
        _menu.SetBounds(0, _ust.Bottom, _menuGenisligi, ClientSize.Height - _ust.Height);
        _menu.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple; // içeriğin üstünde ayırt edilsin
        _menu.Visible = true;
        _menu.BringToFront();
        _kapatmaSayaci.Start();
    }

    private void GeciciMenuyuKapat()
    {
        if (_menuSabit || !_menuGecici)
        {
            return;
        }

        _kapatmaSayaci.Stop();
        _menuGecici = false;
        _menu.Visible = false;
        _menu.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
    }

    private void GeciciMenuKapatmayiDene()
    {
        var fare = Cursor.Position;
        var menuAlani = _menu.RectangleToScreen(_menu.ClientRectangle);
        var tutamakAlani = _tutamak.RectangleToScreen(_tutamak.ClientRectangle);
        if (!menuAlani.Contains(fare) && !tutamakAlani.Contains(fare))
        {
            GeciciMenuyuKapat();
        }
    }

    private static string RolAdi(Rol rol) => rol switch
    {
        Rol.Resepsiyon => "Resepsiyon",
        Rol.Teknisyen => "Teknisyen",
        Rol.Yonetici => "Yönetici",
        _ => rol.ToString(),
    };
}
