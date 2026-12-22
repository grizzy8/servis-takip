using System.ComponentModel;
using System.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Raporlar;
using ServisTakip.Application.Sunum;
using Serilog;

namespace ServisTakip.UI.Ekranlar;

/// <summary>Raporlar sayfası (R1, R2, R4): tarih aralığı, üç sekmede tablo ve yazdırma önizlemesi. Yalnızca görünümdür.</summary>
public sealed class RaporSayfasi : XtraUserControl, IRaporSayfasiGorunumu
{
    private sealed class Sekme
    {
        public required RaporTuru Tur { get; init; }
        public required XtraTabPage Sayfa { get; init; }
        public required GridControl Grid { get; init; }
        public required GridView Gorunum { get; init; }
        public required LabelControl Ozet { get; init; }
    }

    private readonly RaporSayfasiPresenter _presenter;
    private readonly DateEdit _baslangic = new();
    private readonly DateEdit _bitis = new();
    private readonly SimpleButton _raporla = new() { Text = "Raporla" };
    private readonly SimpleButton _onizle = new() { Text = "Önizle / Yazdır" };
    private readonly XtraTabControl _sekmeler = new() { Dock = DockStyle.Fill };
    private readonly List<Sekme> _liste = [];

    public RaporSayfasi(RaporServisi servis, Oturum oturum)
    {
        Dock = DockStyle.Fill;
        _presenter = new RaporSayfasiPresenter(this, servis, oturum, hata => Log.Error(hata, "Rapor sayfasında hata"));

        var (bas, bit) = RaporSayfasiPresenter.VarsayilanAralik(DateTime.UtcNow);
        _baslangic.DateTime = bas.ToDateTime(TimeOnly.MinValue);
        _bitis.DateTime = bit.ToDateTime(TimeOnly.MinValue);

        var baslik = new PanelControl { Dock = DockStyle.Top, Height = 52, Tag = new Boyut(Yukseklik: 52), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        var etiket = new LabelControl { Text = "Raporlar", Tag = new Boyut(X: 12, Y: 10) };
        etiket.Appearance.Font = new Font(etiket.Appearance.Font.FontFamily, 15f, FontStyle.Bold);
        baslik.Controls.Add(etiket);

        var filtre = new PanelControl { Dock = DockStyle.Top, Height = 56, Tag = new Boyut(Yukseklik: 56), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        _baslangic.Tag = new Boyut(150, 26, 100, 14);
        _bitis.Tag = new Boyut(150, 26, 340, 14);
        _raporla.Tag = new Boyut(110, 32, 510, 10);
        _onizle.Tag = new Boyut(160, 32, 630, 10);
        filtre.Controls.AddRange(
        [
            new LabelControl { Text = "Başlangıç", Tag = new Boyut(X: 12, Y: 20) },
            _baslangic,
            new LabelControl { Text = "Bitiş", Tag = new Boyut(X: 280, Y: 20) },
            _bitis,
            _raporla,
            _onizle,
        ]);

        SekmeEkle(RaporTuru.AylikGelir, "Aylık Gelir");
        SekmeEkle(RaporTuru.AcikIsEmirleri, "Açık İş Emirleri");
        SekmeEkle(RaporTuru.ParcaKullanimi, "En Çok Kullanılan Parçalar");

        Controls.Add(_sekmeler);
        Controls.Add(filtre);
        Controls.Add(baslik);

        _raporla.Click += (_, _) => Olay.Calistir(() => _presenter.YukleAsync(), "Rapor yükleme");
        _onizle.Click += (_, _) => Olay.Calistir(() => _presenter.OnizleAsync(SeciliTur()), "Rapor önizleme");
        Load += (_, _) =>
        {
            Olay.OlcekleriUygula(this);
            Olay.Calistir(() => _presenter.YukleAsync(), "Rapor yükleme");
        };
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateOnly Baslangic => DateOnly.FromDateTime(_baslangic.DateTime);

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateOnly Bitis => DateOnly.FromDateTime(_bitis.DateTime);

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Mesgul
    {
        set
        {
            _raporla.Enabled = !value;
            _onizle.Enabled = !value;
            UseWaitCursor = value;
        }
    }

    public void HataGoster(string mesaj) =>
        Olay.Mesaj(FindForm(), mesaj, "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public void OnizlemeAc(RaporTablosu tablo) => TabloRaporu.Onizle(tablo);

    public void TabloGoster(RaporTuru tur, RaporTablosu tablo)
    {
        var sekme = _liste.Single(s => s.Tur == tur);
        var veri = new DataTable();
        for (var i = 0; i < tablo.Kolonlar.Count; i++)
        {
            veri.Columns.Add("k" + i, typeof(string));
        }

        foreach (var satir in tablo.Satirlar)
        {
            veri.Rows.Add([.. satir.Cast<object>()]);
        }

        sekme.Gorunum.Columns.Clear();
        sekme.Grid.DataSource = veri;
        for (var i = 0; i < tablo.Kolonlar.Count; i++)
        {
            sekme.Gorunum.Columns["k" + i].Caption = tablo.Kolonlar[i];
            sekme.Gorunum.Columns["k" + i].Visible = true;
        }

        sekme.Ozet.Text = string.Join(";   ", tablo.Ozet);
    }

    private RaporTuru SeciliTur() => _liste.First(s => s.Sayfa == _sekmeler.SelectedTabPage).Tur;

    private void SekmeEkle(RaporTuru tur, string baslik)
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        var gorunum = new GridView(grid);
        grid.MainView = gorunum;
        gorunum.OptionsBehavior.Editable = false;
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.ShowIndicator = false;
        gorunum.OptionsView.ColumnAutoWidth = true;
        gorunum.OptionsCustomization.AllowGroup = false;
        TasarimSistemi.GridStilUygula(grid, gorunum);

        var ozet = new LabelControl { Dock = DockStyle.Bottom, Height = 36, Tag = new Boyut(Yukseklik: 36), Text = " " };
        ozet.Appearance.Font = new Font(ozet.Appearance.Font, FontStyle.Bold);

        var sayfa = new XtraTabPage { Text = baslik };
        sayfa.Controls.Add(grid);
        sayfa.Controls.Add(ozet);
        _sekmeler.TabPages.Add(sayfa);
        _liste.Add(new Sekme { Tur = tur, Sayfa = sayfa, Grid = grid, Gorunum = gorunum, Ozet = ozet });
    }
}
