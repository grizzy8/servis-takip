using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using Serilog;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Sunum;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// Giriş ekranı (K1). Yalnızca görünümdür: alanları okur, mesajı gösterir; karar <see cref="GirisPresenter"/>'dadır.
/// Başarılı girişte <see cref="DialogResult.OK"/> ile kapanır ve <see cref="Oturum"/> dolar.
/// </summary>
public sealed class GirisFormu : XtraForm, IGirisGorunumu
{
    private const int TemelGenislik = 440; // 96 DPI'daki istemci alanı
    private const int TemelYukseklik = 270;

    private readonly GirisPresenter _presenter;
    private readonly TextEdit _kullaniciAdi = new();
    private readonly TextEdit _parola = new();
    private readonly SimpleButton _girisDugmesi = new() { Text = "Giriş Yap" };
    private readonly LabelControl _hataEtiketi = new();
    private readonly LayoutControl _yerlesim = new() { Dock = DockStyle.Fill };

    public GirisFormu(GirisServisi servis)
    {
        ArgumentNullException.ThrowIfNull(servis);
        _presenter = new GirisPresenter(this, servis, hata => Log.Warning(hata, "Giriş sırasında hata"));

        Text = "Servis Takip - Giriş";
        GorunumAyarlari.SimgeUygula(this);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        AcceptButton = _girisDugmesi;

        YerlesimiKur();
        _girisDugmesi.Click += (_, _) => Olay.Calistir(() => _presenter.GirisYapAsync(), "Giriş");
        // Boyut, formun gerçek ekran ölçeğine (DPI) göre Load'da verilir; içerik ölçeklenirken çerçevenin dar kalmasını önler.
        Load += (_, _) =>
        {
            ClientSize = new Size(TemelGenislik * DeviceDpi / 96, TemelYukseklik * DeviceDpi / 96);
            CenterToScreen();
        };
        Shown += (_, _) => _kullaniciAdi.Focus();
    }

    /// <summary>Başarılı girişten sonra dolu olur.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Oturum? Oturum { get; private set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string KullaniciAdi => _kullaniciAdi.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Parola => _parola.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Mesgul
    {
        set
        {
            _kullaniciAdi.Enabled = !value;
            _parola.Enabled = !value;
            _girisDugmesi.Enabled = !value;
            UseWaitCursor = value;
        }
    }

    public void HataGoster(string mesaj)
    {
        _hataEtiketi.Text = mesaj;
        _hataEtiketi.Visible = true;
    }

    public void ParolayiTemizle()
    {
        _parola.Text = string.Empty;
        _parola.Focus();
    }

    public void GirisTamamlandi(Oturum oturum)
    {
        Oturum = oturum;
        DialogResult = DialogResult.OK;
    }

    private void YerlesimiKur()
    {
        _parola.Properties.UseSystemPasswordChar = true;
        _kullaniciAdi.Properties.MaxLength = 64;
        _parola.Properties.MaxLength = 256;

        var baslik = new LabelControl { Text = "Servis İş Emri Takibi" };
        baslik.Appearance.Font = new Font(baslik.Appearance.Font.FontFamily, 16f, FontStyle.Bold);

        _hataEtiketi.Appearance.ForeColor = Color.Firebrick;
        _hataEtiketi.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _hataEtiketi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _hataEtiketi.Visible = false;

        _yerlesim.BeginUpdate();
        try
        {
            _yerlesim.Root.GroupBordersVisible = false;
            _yerlesim.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(24);

            var baslikOgesi = _yerlesim.AddItem(string.Empty, baslik);
            baslikOgesi.TextVisible = false;
            _yerlesim.AddItem("Kullanıcı adı", _kullaniciAdi).TextLocation = DevExpress.Utils.Locations.Top;
            _yerlesim.AddItem("Parola", _parola).TextLocation = DevExpress.Utils.Locations.Top;

            var hataOgesi = _yerlesim.AddItem(string.Empty, _hataEtiketi);
            hataOgesi.TextVisible = false;

            var dugmeOgesi = _yerlesim.AddItem(string.Empty, _girisDugmesi);
            dugmeOgesi.TextVisible = false;
            dugmeOgesi.MaxSize = new Size(0, 36);
            dugmeOgesi.MinSize = new Size(0, 36);
            dugmeOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
        }
        finally
        {
            _yerlesim.EndUpdate();
        }

        Controls.Add(_yerlesim);
    }
}
