using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Serilog;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.Ai;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Sunum;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Enums;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// İş emri listesi (I4): süzgeçler, arama, sayfalama ve "Yeni İş Emri". Yalnızca görünümdür; karar
/// <see cref="IsEmriListePresenter"/>'dadır. Teknisyen rolünde teknisyen süzgeci ve yeni iş emri düğmesi gizlenir.
/// </summary>
public sealed class IsEmriListeSayfasi : XtraUserControl, IIsEmriListeGorunumu
{
    private const int AramaGecikmesiMs = 300;

    private sealed record Gosterimi(
        int Id, string IsEmriNo, string Durum, string Acilis, string Musteri, string Cihaz, string Teknisyen,
        string Toplam, string Bakiye, IsEmriDurumu DurumKodu, decimal BakiyeSayi);

    private readonly IsEmriListePresenter _presenter;
    private readonly IsEmriAcmaServisi _acma;
    private readonly MusteriServisi _musteriler;
    private readonly CihazServisi _cihazlar;
    private readonly IsEmriSorguServisi _sorgu;
    private readonly IsEmriIslemServisi _islem;
    private readonly ParcaKullanimServisi _parcaIslem;
    private readonly HizmetKullanimServisi _hizmetIslem;
    private readonly OdemeServisi _odeme;
    private readonly KalemSecenekleriServisi _secenekler;
    private readonly AiOneriServisi _aiOneri;
    private readonly KategoriBilgiServisi _kategoriBilgi;
    private readonly KullaniciYonetimServisi _kullanicilar;
    private readonly Oturum _oturum;

    private readonly TextEdit _arama = new();
    private readonly CheckedComboBoxEdit _durum = new();
    private readonly ComboBoxEdit _teknisyen = new();
    private readonly LabelControl _teknisyenEtiketi = new() { Text = "Teknisyen" };
    private readonly DateEdit _baslangic = new();
    private readonly DateEdit _bitis = new();
    private readonly SimpleButton _temizle = new() { Text = "Süzgeçleri temizle" };
    private readonly SimpleButton _yenile = new() { Text = "Yenile" };
    private readonly SimpleButton _yeni = new() { Text = "Yeni İş Emri", Visible = false };
    private readonly SimpleButton _onceki = new() { Text = "‹ Önceki" };
    private readonly SimpleButton _sonraki = new() { Text = "Sonraki ›" };
    private readonly LabelControl _sayfaBilgisi = new() { Text = " " };
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _gorunum;
    private readonly System.Windows.Forms.Timer _aramaZamanlayici = new() { Interval = AramaGecikmesiMs };
    private readonly List<SimpleButton> _komutDugmeleri;

    private IReadOnlyList<TeknisyenSecenegi> _teknisyenler = [];
    private bool _guncelleniyor;
    private string? _bosSonucNotu;
    private string _uygulananDurumlar = string.Empty;

    public IsEmriListeSayfasi(
        IsEmriSorguServisi sorgu,
        IsEmriIslemServisi islem,
        ParcaKullanimServisi parcaIslem,
        HizmetKullanimServisi hizmetIslem,
        OdemeServisi odeme,
        KalemSecenekleriServisi secenekler,
        AiOneriServisi aiOneri,
        KategoriBilgiServisi kategoriBilgi,
        KullaniciYonetimServisi kullanicilar,
        IsEmriAcmaServisi acma,
        MusteriServisi musteriler,
        CihazServisi cihazlar,
        Oturum oturum)
    {
        _sorgu = sorgu ?? throw new ArgumentNullException(nameof(sorgu));
        _islem = islem ?? throw new ArgumentNullException(nameof(islem));
        _parcaIslem = parcaIslem ?? throw new ArgumentNullException(nameof(parcaIslem));
        _hizmetIslem = hizmetIslem ?? throw new ArgumentNullException(nameof(hizmetIslem));
        _odeme = odeme ?? throw new ArgumentNullException(nameof(odeme));
        _secenekler = secenekler ?? throw new ArgumentNullException(nameof(secenekler));
        _aiOneri = aiOneri ?? throw new ArgumentNullException(nameof(aiOneri));
        _kategoriBilgi = kategoriBilgi ?? throw new ArgumentNullException(nameof(kategoriBilgi));
        _kullanicilar = kullanicilar ?? throw new ArgumentNullException(nameof(kullanicilar));
        _acma = acma ?? throw new ArgumentNullException(nameof(acma));
        _musteriler = musteriler ?? throw new ArgumentNullException(nameof(musteriler));
        _cihazlar = cihazlar ?? throw new ArgumentNullException(nameof(cihazlar));
        _oturum = oturum ?? throw new ArgumentNullException(nameof(oturum));
        _presenter = new IsEmriListePresenter(this, sorgu, kullanicilar, oturum, hata => Log.Error(hata, "İş emri listesinde hata"));

        Dock = DockStyle.Fill;
        _gorunum = GridYardimcilari.Kur(
            _grid,
            ("IsEmriNo", "İş Emri No", 110), ("Durum", "Durum", 100), ("Acilis", "Açılış", 120), ("Musteri", "Müşteri", 160),
            ("Cihaz", "Cihaz", 160), ("Teknisyen", "Teknisyen", 120), ("Toplam", "Toplam", 90), ("Bakiye", "Bakiye", 90));
        _gorunum.OptionsCustomization.AllowFilter = false; // süzgeç üstteki çubukta (sunucu tarafı); sütun süzgeci yalnızca ekrandaki sayfayı daraltıp yanıltır
        _gorunum.OptionsCustomization.AllowSort = false; // metin olarak biçimli sütunlar yanıltıcı sıralanır; liste zaten yeniden eskiye

        TasarimSistemi.KolonHizala(_gorunum, "IsEmriNo", HorzAlignment.Near, kalin: true);
        TasarimSistemi.KolonHizala(_gorunum, "Toplam", HorzAlignment.Far);
        TasarimSistemi.KolonHizala(_gorunum, "Bakiye", HorzAlignment.Far);
        _gorunum.CustomDrawCell += (_, e) =>
        {
            if (e.Column.FieldName == "Durum" && _gorunum.GetRow(e.RowHandle) is Gosterimi g)
            {
                TasarimSistemi.DurumHucresiCiz(e, g.DurumKodu, g.Durum);
            }
        };
        _gorunum.RowCellStyle += (_, e) =>
        {
            // Ödenmemiş bakiye dikkat çeksin; teslim edilmiş / iptal satırlar soluk kalsın.
            if (e.Column.FieldName == "Bakiye" && _gorunum.GetRow(e.RowHandle) is Gosterimi g && g.BakiyeSayi > 0
                && g.DurumKodu is not (IsEmriDurumu.TeslimEdildi or IsEmriDurumu.Iptal))
            {
                e.Appearance.ForeColor = TasarimSistemi.BakiyeMetin;
            }
        };

        _gorunum.CustomDrawEmptyForeground += (_, e) =>
        {
            e.Appearance.ForeColor = Color.DimGray;
            e.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            e.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
            e.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
            var alan = Rectangle.Inflate(e.Bounds, -16, -16);
            e.Appearance.DrawString(e.Cache, _bosSonucNotu ?? "Gösterilecek kayıt yok.", alan);
            e.Handled = true;
        };

        _komutDugmeleri = [_temizle, _yenile, _yeni, _onceki, _sonraki];
        YerlesimiKur();
        OlaylariBagla();
        Load += (_, _) =>
        {
            Olay.OlcekleriUygula(this);
            Olay.Calistir(() => _presenter.YukleAsync(), "İş emri listesi yükleme");
        };
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IsEmriFiltreSecimi Filtre
    {
        get
        {
            var durum = SeciliDurumlar();
            var teknisyen = Secili(_teknisyen, _teknisyenler) ?? new TeknisyenSecenegi("Tüm teknisyenler", null, false);
            var arama = string.IsNullOrWhiteSpace(_arama.Text) ? null : _arama.Text;
            return new IsEmriFiltreSecimi(durum, teknisyen, Gun(_baslangic), Gun(_bitis), arama);
        }
    }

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
                SayfaDugmeleriniGuncelle();
            }
        }
    }

    private SayfaBilgisi _sayfa = new(1, 1, 0);

    public void ArayuzuKur(IReadOnlyList<DurumSecenegi> durumlar, IReadOnlyList<TeknisyenSecenegi>? teknisyenler, bool yeniIsEmriGorunur)
    {
        _guncelleniyor = true;
        try
        {
            _durum.Properties.Items.Clear();
            foreach (var d in durumlar)
            {
                _durum.Properties.Items.Add(new CheckedListBoxItem(d.Durumlar!.Single(), d.Baslik));
            }

            DurumSecimiTemizle();

            _teknisyenler = teknisyenler ?? [];
            _teknisyen.Properties.Items.Clear();
            _teknisyen.Properties.Items.AddRange(_teknisyenler.Select(t => t.Baslik).ToArray());
            if (_teknisyenler.Count > 0)
            {
                _teknisyen.SelectedIndex = 0;
            }

            _teknisyen.Visible = teknisyenler is not null;
            _teknisyenEtiketi.Visible = teknisyenler is not null;
            _yeni.Visible = yeniIsEmriGorunur;
        }
        finally
        {
            _guncelleniyor = false;
        }
    }

    public void BosSonucNotuAyarla(string? not) => _bosSonucNotu = not;

    public void SatirlariGoster(IReadOnlyList<IsEmriListeSatiri> satirlar, SayfaBilgisi sayfa, int? seciliId)
    {
        _sayfa = sayfa;
        var gosterim = satirlar
            .Select(s => new Gosterimi(
                s.Id, s.IsEmriNo, Gosterim.DurumAdi(s.Durum), Gosterim.Tarih(s.AcilisTarihi), s.MusteriAdSoyad,
                $"{s.CihazMarka} {s.CihazModel}", s.TeknisyenAdSoyad ?? "Atanmadı", Gosterim.Para(s.Toplam), Gosterim.Para(s.Bakiye), s.Durum, s.Bakiye))
            .ToList();
        _grid.DataSource = gosterim;

        var handle = GridControl.InvalidRowHandle;
        for (var i = 0; seciliId is not null && i < _gorunum.DataRowCount; i++)
        {
            if (_gorunum.GetRow(i) is Gosterimi g && g.Id == seciliId)
            {
                handle = i;
                break;
            }
        }

        _gorunum.FocusedRowHandle = handle;
        _sayfaBilgisi.Text = sayfa.ToplamKayit == 0
            ? "Kayıt yok"
            : $"Sayfa {sayfa.Sayfa} / {sayfa.SayfaSayisi}, toplam {sayfa.ToplamKayit} iş emri";
        SayfaDugmeleriniGuncelle();
    }

    public void FiltreleriSifirla()
    {
        _aramaZamanlayici.Stop();
        _guncelleniyor = true;
        try
        {
            DurumSecimiTemizle();
            if (_teknisyenler.Count > 0)
            {
                _teknisyen.SelectedIndex = 0;
            }

            _baslangic.EditValue = null;
            _bitis.EditValue = null;
            _arama.Text = string.Empty;
        }
        finally
        {
            _guncelleniyor = false;
        }
    }

    public void HataGoster(string mesaj) =>
        Olay.Mesaj(FindForm(), mesaj, "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public int? KabulFormunuAc()
    {
        using var form = new IsEmriKabulFormu(_acma, _musteriler, _cihazlar, _sorgu, _oturum);
        return Olay.Modal(() => form.ShowDialog(FindForm())) == DialogResult.OK ? form.KaydedilenId : null;
    }

    public bool DetayFormunuAc(int isEmriId)
    {
        using var form = new IsEmriDetayFormu(isEmriId, _sorgu, _islem, _parcaIslem, _hizmetIslem, _odeme, _secenekler, _aiOneri, _kategoriBilgi, _kullanicilar, _oturum);
        Olay.Modal(() => form.ShowDialog(FindForm()));
        return form.Degisti;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _aramaZamanlayici.Dispose();
        }

        base.Dispose(disposing);
    }

    private static T? Secili<T>(ComboBoxEdit kutu, IReadOnlyList<T> secenekler) where T : class =>
        kutu.SelectedIndex >= 0 && kutu.SelectedIndex < secenekler.Count ? secenekler[kutu.SelectedIndex] : null;

    /// <summary>İşaretli durumlardan süzgeç seçeneği üretir; hiçbiri işaretli değilse süzgeç yoktur (tüm durumlar).</summary>
    private DurumSecenegi SeciliDurumlar()
    {
        var secili = _durum.Properties.Items
            .Where(i => i.CheckState == CheckState.Checked && i.Value is IsEmriDurumu)
            .Select(i => (IsEmriDurumu)i.Value!)
            .ToList();
        return secili.Count == 0
            ? new DurumSecenegi("Tüm durumlar", null)
            : new DurumSecenegi(string.Join(", ", secili.Select(Gosterim.DurumAdi)), secili);
    }

    private void DurumSecimiTemizle()
    {
        foreach (CheckedListBoxItem oge in _durum.Properties.Items)
        {
            oge.CheckState = CheckState.Unchecked;
        }

        _durum.RefreshEditValue();
        _uygulananDurumlar = string.Empty;
    }

    private static DateOnly? Gun(DateEdit kutu) => kutu.EditValue is DateTime t ? DateOnly.FromDateTime(t) : null;

    private void SayfaDugmeleriniGuncelle()
    {
        _onceki.Enabled = _sayfa.OncekiVar;
        _sonraki.Enabled = _sayfa.SonrakiVar;
    }

    private void SecileniAc(int satir)
    {
        if (_gorunum.GetRow(satir) is Gosterimi g)
        {
            Olay.Calistir(() => _presenter.DetayAcAsync(g.Id), "İş emri detayı");
        }
    }

    private void FiltreDegisti()
    {
        if (_guncelleniyor)
        {
            return;
        }

        Olay.Calistir(() => _presenter.FiltreDegistiAsync(), "İş emri süzgeci");
    }

    private void OlaylariBagla()
    {
        _aramaZamanlayici.Tick += (_, _) =>
        {
            _aramaZamanlayici.Stop();
            FiltreDegisti();
        };
        _arama.EditValueChanged += (_, _) =>
        {
            if (!_guncelleniyor)
            {
                _aramaZamanlayici.Stop();
                _aramaZamanlayici.Start();
            }
        };
        _arama.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                _aramaZamanlayici.Stop();
                FiltreDegisti();
            }
        };
        // Çoklu seçimde her işarette sorgu atılmasın: açılır liste kapanınca, seçim değiştiyse süzgeç uygulanır.
        _durum.Closed += (_, _) =>
        {
            var secim = string.Join(",", SeciliDurumlar().Durumlar?.Select(d => (int)d) ?? []);
            if (secim != _uygulananDurumlar)
            {
                _uygulananDurumlar = secim;
                FiltreDegisti();
            }
        };
        _teknisyen.SelectedIndexChanged += (_, _) => FiltreDegisti();
        _baslangic.EditValueChanged += (_, _) => FiltreDegisti();
        _bitis.EditValueChanged += (_, _) => FiltreDegisti();

        _gorunum.RowStyle += (_, e) =>
        {
            if (e.RowHandle < 0 || _gorunum.GetRow(e.RowHandle) is not Gosterimi g)
            {
                return;
            }

            if (g.DurumKodu is IsEmriDurumu.TeslimEdildi or IsEmriDurumu.Iptal)
            {
                e.Appearance.ForeColor = TasarimSistemi.MetinIkincil;
            }
        };

        _gorunum.DoubleClick += (_, _) =>
        {
            var vurus = _gorunum.CalcHitInfo(_grid.PointToClient(MousePosition));
            if (vurus.InRow)
            {
                SecileniAc(vurus.RowHandle);
            }
        };
        _grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                SecileniAc(_gorunum.FocusedRowHandle);
            }
        };

        _temizle.Click += (_, _) => Olay.Calistir(() => _presenter.FiltreleriTemizleAsync(), "Süzgeçleri temizleme");
        _yenile.Click += (_, _) => Olay.Calistir(() => _presenter.YenileAsync(), "İş emri listesini yenileme");
        _yeni.Click += (_, _) => Olay.Calistir(() => _presenter.YeniIsEmriAsync(), "Yeni iş emri");
        _onceki.Click += (_, _) => Olay.Calistir(() => _presenter.OncekiSayfaAsync(), "Önceki sayfa");
        _sonraki.Click += (_, _) => Olay.Calistir(() => _presenter.SonrakiSayfaAsync(), "Sonraki sayfa");
    }

    private void YerlesimiKur()
    {
        _arama.Properties.NullValuePrompt = "İş emri no, müşteri adı, IMEI ya da seri no ile ara...";
        _arama.Properties.NullValuePromptShowForEmptyValue = true;
        _arama.Properties.MaxLength = 100;
        foreach (var kutu in new BaseEdit[] { _arama, _durum, _teknisyen, _baslangic, _bitis })
        {
            ((DevExpress.XtraEditors.Repository.RepositoryItemTextEdit)kutu.Properties).AutoHeight = false; // yükseklik düğmelerle aynı olsun
        }

        _durum.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _durum.Properties.SelectAllItemVisible = false;
        _durum.Properties.NullText = "Tüm durumlar";
        _durum.Properties.NullValuePrompt = "Tüm durumlar"; // hiçbiri işaretli değilken kutu boş görünmesin
        _durum.Properties.NullValuePromptShowForEmptyValue = true;
        _teknisyen.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (var tarih in new[] { _baslangic, _bitis })
        {
            tarih.Properties.AllowNullInput = DefaultBoolean.True;
            tarih.Properties.NullValuePrompt = "gg.aa.yyyy";
            tarih.Properties.NullValuePromptShowForEmptyValue = true;
            tarih.EditValue = null; // varsayılan bugünün tarihi olmasın: süzgeç sessizce açık kalmasın
        }

        TasarimSistemi.Birincil(_yeni);
        TasarimSistemi.Ikincil(_yenile);
        TasarimSistemi.Ikincil(_temizle);
        TasarimSistemi.Ikincil(_onceki);
        TasarimSistemi.Ikincil(_sonraki);

        Controls.Add(_grid);
        Controls.Add(AltSatiriKur());
        Controls.Add(UstPaneliKur());
    }

    private Control UstPaneliKur()
    {
        var panel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 112,
            Tag = new Boyut(Yukseklik: 112),
            BorderStyle = BorderStyles.NoBorder,
        };

        // Kutuların ve düğmelerin hepsi aynı yükseklikte (28) ve aynı hizada.
        _arama.Tag = new Boyut(520, 28, 8, 8);
        _yeni.Tag = new Boyut(150, 28, 540, 8);
        _yenile.Tag = new Boyut(90, 28, 698, 8);

        var durumEtiketi = new LabelControl { Text = "Durum", Tag = new Boyut(X: 8, Y: 50) };
        _durum.Tag = new Boyut(170, 28, 8, 72);
        _teknisyenEtiketi.Tag = new Boyut(X: 190, Y: 50);
        _teknisyen.Tag = new Boyut(170, 28, 190, 72);
        var baslangicEtiketi = new LabelControl { Text = "Açılış tarihi (başlangıç)", Tag = new Boyut(X: 372, Y: 50) };
        _baslangic.Tag = new Boyut(150, 28, 372, 72);
        var bitisEtiketi = new LabelControl { Text = "Bitiş", Tag = new Boyut(X: 530, Y: 50) };
        _bitis.Tag = new Boyut(150, 28, 530, 72);
        _temizle.Tag = new Boyut(150, 28, 690, 72);

        panel.Controls.AddRange(
        [
            _arama, _yeni, _yenile, durumEtiketi, _durum, _teknisyenEtiketi, _teknisyen,
            baslangicEtiketi, _baslangic, bitisEtiketi, _bitis, _temizle,
        ]);
        return panel;
    }

    private Control AltSatiriKur()
    {
        var panel = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            Tag = new Boyut(Yukseklik: 48),
            BorderStyle = BorderStyles.NoBorder,
        };
        _onceki.Tag = new Boyut(100, 32, 8, 8);
        _sonraki.Tag = new Boyut(100, 32, 116, 8);
        _sayfaBilgisi.Tag = new Boyut(X: 232, Y: 16);
        panel.Controls.AddRange([_onceki, _sonraki, _sayfaBilgisi]);
        return panel;
    }
}
