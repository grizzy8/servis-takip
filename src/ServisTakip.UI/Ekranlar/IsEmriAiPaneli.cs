using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using ServisTakip.Application.Ai;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain.Enums;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// Arıza kategorisi paneli (A1, A2, A5, A6): AI önerisi alma, kategori onaylama/düzeltme ve onaylı kategorinin sabit
/// tablodan gelen süre ve parça türleri. Yalnızca görünümdür; kararlar <see cref="IsEmriDetayPresenter"/>'dadır, burada
/// düğmeler gizlenir. AI kapalıyken (anahtar yok) panel çalışır, yalnızca öneri düğmesi yoktur ve kategori elle seçilir.
/// </summary>
public sealed class IsEmriAiPaneli : XtraUserControl
{
    private const string Seciniz = "— kategori seçin —";
    private const string KisiselVeriUyarisi =
        "Şikâyet metni yapay zekâ analizine gönderilir. Telefon, e-posta ve IMEI otomatik maskelenir; ad-soyad maskelenmez, "
        + "bu yüzden şikâyet metnine kişisel bilgi yazılmamalıdır.";

    private readonly LabelControl _uyari = new() { Text = KisiselVeriUyarisi, AutoSizeMode = LabelAutoSizeMode.Vertical };
    private readonly LabelControl _durum = new() { Text = " ", AutoSizeMode = LabelAutoSizeMode.Vertical };
    private readonly SimpleButton _oneriAl = new() { Text = "AI Önerisi Al" };
    private readonly LabelControl _kapaliNotu = new() { Text = " ", AutoSizeMode = LabelAutoSizeMode.Vertical };
    private readonly LabelControl _kategoriEtiketi = new() { Text = "Kategori (onaylanacak ya da düzeltilecek)" };
    private readonly ComboBoxEdit _kategori = new();
    private readonly SimpleButton _onayla = new() { Text = "Kategoriyi Onayla" };
    private readonly LabelControl _ozet = new() { Text = " ", AutoSizeMode = LabelAutoSizeMode.Vertical };

    private IReadOnlyList<KategoriBilgisi> _secenekler = [];
    private int? _onayliKategoriId;

    public IsEmriAiPaneli()
    {
        Dock = DockStyle.Fill;
        _uyari.Appearance.ForeColor = Color.DimGray;
        _uyari.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _durum.Appearance.Font = new Font(_durum.Appearance.Font, FontStyle.Bold);
        _kapaliNotu.Appearance.ForeColor = Color.DimGray;
        _kapaliNotu.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _ozet.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _kategori.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;

        _uyari.Tag = new Boyut(620, 44, 6, 8);
        _durum.Tag = new Boyut(620, 24, 6, 62);
        _oneriAl.Tag = new Boyut(160, 32, 6, 96);
        _kapaliNotu.Tag = new Boyut(440, 32, 176, 102);
        _kategoriEtiketi.Tag = new Boyut(X: 6, Y: 152);
        _kategori.Tag = new Boyut(400, 26, 6, 176);
        _onayla.Tag = new Boyut(190, 32, 414, 174);
        _ozet.Tag = new Boyut(620, 60, 6, 222);
        Controls.AddRange([_uyari, _durum, _oneriAl, _kapaliNotu, _kategoriEtiketi, _kategori, _onayla, _ozet]);

        _oneriAl.Click += (_, _) => AiOneriIstendi?.Invoke();
        // Listeden seçilen kategorinin süre ve parça türleri onaydan önce de görünsün.
        _kategori.SelectedIndexChanged += (_, _) =>
        {
            if (SeciliKategori() is { } secili)
            {
                _ozet.Text = Gosterim.KategoriOzeti(secili, onayli: secili.Id == _onayliKategoriId);
            }
        };
        _onayla.Click += (_, _) =>
        {
            if (SeciliKategori() is not { } secilen)
            {
                Olay.Mesaj(FindForm(), "Onaylanacak kategoriyi seçin.", "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            KategoriOnayIstendi?.Invoke(secilen.Id);
        };
    }

    public event Action? AiOneriIstendi;

    public event Action<int>? KategoriOnayIstendi;

    /// <summary>Komut çalışırken çift tıklamayı engeller.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Mesgul
    {
        set
        {
            _oneriAl.Enabled = !value;
            _onayla.Enabled = !value;
        }
    }

    public void Goster(IsEmriDetayi detay, AiEylemleri ai)
    {
        var tumu = ai.Kategoriler;
        var oneri = tumu.FirstOrDefault(k => k.Id == detay.AiOnerilenKategoriId);
        var onayli = tumu.FirstOrDefault(k => k.Id == detay.OnayliKategoriId);
        var kesinSonuc = detay.AiDurum is AiSonucDurumu.Onerildi or AiSonucDurumu.EminDegil;

        _durum.Text = Gosterim.AiDurumMetni(detay.AiDurum, oneri?.Ad);
        _onayliKategoriId = onayli?.Id;
        _ozet.Text = onayli is null && oneri is not null
            ? Gosterim.KategoriOzeti(oneri, onayli: false)
            : Gosterim.KategoriOzeti(onayli);

        _oneriAl.Visible = ai.Degistirilebilir && ai.AiEtkin && !kesinSonuc;
        _kapaliNotu.Visible = ai.Degistirilebilir && !ai.AiEtkin;
        _kapaliNotu.Text = "AI yapılandırılmamış (anahtar yok): öneri alınamaz, kategoriyi elle seçebilirsiniz.";
        _kategoriEtiketi.Visible = ai.Degistirilebilir;
        _kategori.Visible = ai.Degistirilebilir;
        _onayla.Visible = ai.Degistirilebilir;

        _secenekler = [.. tumu.Where(k => k.Aktif)];
        _kategori.Properties.Items.Clear();
        _kategori.Properties.Items.Add(Seciniz);
        _kategori.Properties.Items.AddRange(_secenekler.Select(k => k.Ad).ToArray());
        var onSecim = (onayli ?? oneri)?.Id;
        _kategori.SelectedIndex = onSecim is { } id ? _secenekler.ToList().FindIndex(k => k.Id == id) + 1 : 0;
    }

    private KategoriBilgisi? SeciliKategori() =>
        _kategori.SelectedIndex > 0 && _kategori.SelectedIndex <= _secenekler.Count ? _secenekler[_kategori.SelectedIndex - 1] : null;
}
