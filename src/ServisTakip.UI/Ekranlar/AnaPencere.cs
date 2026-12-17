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
/// </summary>
public sealed class AnaPencere : XtraForm, IAnaPencereGorunumu
{
    private const string Baslik = "Servis İş Emri Takibi";

    private readonly AnaPencerePresenter _presenter;
    private readonly Oturum _oturum;
    private readonly ISayfaUreticisi _sayfalar;
    private readonly AccordionControl _menu = new() { Dock = DockStyle.Left, Width = 280, Tag = new Boyut(Genislik: 280) };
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
            }
        };
        _cikisDugmesi.Click += (_, _) => CikisOnayiIste();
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
        var ust = new PanelControl { Dock = DockStyle.Top, Height = 48, Tag = new Boyut(Yukseklik: 48) };
        _kullaniciEtiketi.Tag = new Boyut(X: 16, Y: 15);
        _cikisDugmesi.Tag = new Boyut(96, 30, Y: 9);
        _cikisDugmesi.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        ust.Resize += (_, _) => _cikisDugmesi.Left = ust.ClientSize.Width - _cikisDugmesi.Width - Olay.Px(ust, 16);
        ust.Controls.Add(_kullaniciEtiketi);
        ust.Controls.Add(_cikisDugmesi);

        Controls.Add(_icerik);
        Controls.Add(_menu);
        Controls.Add(ust);
    }

    private static string RolAdi(Rol rol) => rol switch
    {
        Rol.Resepsiyon => "Resepsiyon",
        Rol.Teknisyen => "Teknisyen",
        Rol.Yonetici => "Yönetici",
        _ => rol.ToString(),
    };
}
