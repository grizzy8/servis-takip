using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using ServisTakip.Application.Sunum;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// Yönetim sayfalarının ortak iskeleti: başlık, düğme şeridi, "pasifleri göster" kutusu ve satır listesi. Yalnızca
/// görünümdür; kararlar presenter'dadır. Satır seçimi gerektiren komutlar seçili satırın kimliğiyle çağrılır.
/// </summary>
public abstract class YonetimSayfasiTaban<TGosterim> : XtraUserControl, IYonetimGorunumu
    where TGosterim : class
{
    private static readonly Color PasifRenk = Color.Gray;
    private static readonly Color UyariRenk = Color.Firebrick;

    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _gorunum;
    private readonly GridSecimi<TGosterim> _secim;
    private readonly FlowLayoutPanel _dugmeSeridi = new()
    {
        Dock = DockStyle.Top,
        Height = 52,
        Tag = new Boyut(Yukseklik: 52),
        WrapContents = false,
        Padding = new Padding(6, 6, 6, 0),
    };

    private readonly CheckEdit _pasifler = new() { Text = "Pasif kayıtları da göster", Tag = new Boyut(Genislik: 190, Yukseklik: 26) };
    private readonly List<SimpleButton> _komutDugmeleri = [];
    private readonly Func<TGosterim, int> _idAl;
    private int? _seciliId;

    protected YonetimSayfasiTaban(string baslik, Func<TGosterim, int> idAl, params (string Alan, string Baslik, int Genislik)[] kolonlar)
    {
        _idAl = idAl;
        Dock = DockStyle.Fill;
        _gorunum = GridYardimcilari.Kur(_grid, kolonlar);
        _secim = new GridSecimi<TGosterim>(_grid, _gorunum, idAl, id => _seciliId = id);
        _gorunum.RowStyle += (_, e) =>
        {
            if (_gorunum.GetRow(e.RowHandle) is not TGosterim satir)
            {
                return;
            }

            if (Pasif(satir))
            {
                e.Appearance.ForeColor = PasifRenk;
            }
            else if (Uyari(satir))
            {
                e.Appearance.ForeColor = UyariRenk;
            }
        };

        var baslikPaneli = new PanelControl { Dock = DockStyle.Top, Height = 52, Tag = new Boyut(Yukseklik: 52), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        var etiket = new LabelControl { Text = baslik, Tag = new Boyut(X: 12, Y: 10) };
        etiket.Appearance.Font = new Font(etiket.Appearance.Font.FontFamily, 15f, FontStyle.Bold);
        baslikPaneli.Controls.Add(etiket);

        _dugmeSeridi.Controls.Add(_pasifler);
        Controls.Add(_grid);
        Controls.Add(_dugmeSeridi);
        Controls.Add(baslikPaneli);
        _pasifler.CheckedChanged += (_, _) => FiltreDegisti();
        Load += (_, _) =>
        {
            Olay.OlcekleriUygula(this);
            Olay.Calistir(() => YenileAsync(null), "Liste yükleme");
        };
    }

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
        }
    }

    public void HataGoster(string mesaj) =>
        Olay.Mesaj(FindForm(), mesaj, "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public bool OnayIste(string soru) =>
        Olay.Mesaj(FindForm(), soru, "Servis Takip", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    public IReadOnlyList<object?>? GirdiIste(string baslik, IReadOnlyList<AlanTanimi> alanlar)
    {
        using var form = new GirdiFormu(baslik, alanlar);
        return Olay.Modal(() => form.ShowDialog(FindForm())) == DialogResult.OK ? form.Degerler : null;
    }

    /// <summary>Sayfanın listeyi presenter'dan yeniden yüklemesi (filtre değişince ve açılışta).</summary>
    protected abstract Task YenileAsync(int? seciliId);

    protected virtual void FiltreDegisti() => Olay.Calistir(() => YenileAsync(_seciliId), "Liste yenileme");

    /// <summary>Düğme şeridine, seçim gerektirmeyen bir komut düğmesi ekler.</summary>
    protected SimpleButton Dugme(string metin, int genislik, Func<Task> komut, string baglam)
    {
        var dugme = new SimpleButton { Text = metin, Tag = new Boyut(genislik, 32) };
        dugme.Click += (_, _) => Olay.Calistir(komut, baglam);
        _komutDugmeleri.Add(dugme);
        _dugmeSeridi.Controls.Add(dugme);
        _dugmeSeridi.Controls.SetChildIndex(dugme, _komutDugmeleri.Count - 1);
        return dugme;
    }

    /// <summary>Düğme şeridine, seçili satırın kimliğiyle çalışan bir komut düğmesi ekler; seçim yoksa uyarır.</summary>
    protected SimpleButton SecimliDugme(string metin, int genislik, Func<int, Task> komut, string baglam) =>
        Dugme(metin, genislik, () =>
        {
            if (_seciliId is not { } id)
            {
                Olay.Mesaj(FindForm(), "Önce listeden bir satır seçin.", "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return Task.CompletedTask;
            }

            return komut(id);
        }, baglam);

    /// <summary>Şeride ek bir süzgeç kutusu koyar (örn. "yalnızca kritik stok").</summary>
    protected CheckEdit Suzgec(string metin, int genislik)
    {
        var kutu = new CheckEdit { Text = metin, Tag = new Boyut(genislik, 26) };
        kutu.CheckedChanged += (_, _) => FiltreDegisti();
        _dugmeSeridi.Controls.Add(kutu);
        return kutu;
    }

    protected virtual bool Pasif(TGosterim satir) => false;

    protected virtual bool Uyari(TGosterim satir) => false;

    protected void SatirlariGoster(IReadOnlyList<TGosterim> satirlar, int? seciliId)
    {
        _seciliId = seciliId is { } s && satirlar.Any(x => _idAl(x) == s) ? s : null;
        _secim.Goster(satirlar, _seciliId);
    }
}
