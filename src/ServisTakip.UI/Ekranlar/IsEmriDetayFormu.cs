using System.ComponentModel;
using System.Text;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using Serilog;
using ServisTakip.Application.Ai;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Sunum;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// İş emri detay penceresi (I2, I3, I5, I8): bilgiler ve durum geçmişi solda; durum değiştirme, teknisyen atama ve
/// arıza tespiti sağda. Yalnızca görünümdür; hangi eylemin sunulacağı ve kurallar <see cref="IsEmriDetayPresenter"/>'dadır.
/// </summary>
public sealed class IsEmriDetayFormu : XtraForm, IIsEmriDetayGorunumu
{
    private const string GecisSeciniz = "— geçiş seçin —";
    private const string TeknisyenSeciniz = "— teknisyen seçin —";

    private static readonly (IsEmriSonucu Sonuc, string Ad)[] Sonuclar =
    [
        (IsEmriSonucu.Onarildi, "Onarıldı"),
        (IsEmriSonucu.Onarilamadi, "Onarılamadı"),
        (IsEmriSonucu.Iptal, "İptal"),
    ];

    private readonly IsEmriDetayPresenter _presenter;

    private readonly LabelControl _baslik = new() { Text = " ", AllowHtmlString = true };
    private readonly LabelControl _ozet = new() { Text = " " };
    private readonly MemoEdit _bilgi = new() { Dock = DockStyle.Top };
    private readonly IsEmriKalemPaneli _kalemler = new();
    private readonly IsEmriAiPaneli _ai = new();
    private readonly IsEmriBelgePaneli _belgeler = new();
    private readonly LayoutControl _yerlesim = new() { Dock = DockStyle.Fill };

    private readonly ComboBoxEdit _gecis = new();
    private readonly MemoEdit _neden = new();
    private readonly ComboBoxEdit _sonuc = new();
    private readonly CheckEdit _muayeneDegistir = new() { Text = "Muayene ücretini değiştir" };
    private readonly SpinEdit _muayeneUcreti = new();
    private readonly CheckEdit _muayeneAlinir = new() { Text = "Muayene ücreti alınır" };
    private readonly SimpleButton _durumDegistir = new() { Text = "Durumu Değiştir" };

    private readonly ComboBoxEdit _teknisyen = new();
    private readonly SimpleButton _ata = new() { Text = "Teknisyeni Ata" };

    private readonly MemoEdit _tespit = new();
    private readonly SpinEdit _tahmini = new();
    private readonly TextEdit _kilitNedeni = new();
    private readonly LabelControl _tespitIpucu = new() { AutoSizeMode = LabelAutoSizeMode.Vertical };
    private readonly SimpleButton _tespitKaydet = new() { Text = "Tespiti Kaydet" };
    private readonly SimpleButton _kapat = new() { Text = "Kapat", DialogResult = DialogResult.Cancel };

    private LayoutControlGroup _durumGrubu = null!;
    private LayoutControlGroup _atamaGrubu = null!;
    private LayoutControlGroup _tespitGrubu = null!;
    private LayoutControlItem _nedenOgesi = null!;
    private LayoutControlItem _sonucOgesi = null!;
    private LayoutControlItem _muayeneDegistirOgesi = null!;
    private LayoutControlItem _muayeneUcretiOgesi = null!;
    private LayoutControlItem _muayeneAlinirOgesi = null!;
    private LayoutControlItem _kilitNedeniOgesi = null!;
    private LayoutControlItem _tespitIpucuOgesi = null!;

    private readonly List<SimpleButton> _komutDugmeleri;
    private IReadOnlyList<DurumGecisSecenegi> _gecisler = [];
    private IReadOnlyList<AtamaSecenegi> _atanabilirler = [];
    private string _yuklenenTespit = string.Empty;
    private decimal? _yuklenenTahmini;
    private bool _yuklendi;
    private bool _guncelleniyor;

    public IsEmriDetayFormu(
        int isEmriId,
        IsEmriSorguServisi sorgu,
        IsEmriIslemServisi islem,
        ParcaKullanimServisi parcaIslem,
        HizmetKullanimServisi hizmetIslem,
        OdemeServisi odeme,
        KalemSecenekleriServisi secenekler,
        AiOneriServisi aiOneri,
        KategoriBilgiServisi kategoriBilgi,
        KullaniciYonetimServisi kullanicilar,
        Oturum oturum)
    {
        _presenter = new IsEmriDetayPresenter(
            this, isEmriId, sorgu, islem, parcaIslem, hizmetIslem, odeme, secenekler, aiOneri, kategoriBilgi, kullanicilar, oturum,
            hata => Log.Error(hata, "İş emri detayında hata"));

        Text = "İş Emri Detayı";
        GorunumAyarlari.SimgeUygula(this);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        CancelButton = _kapat;

        _komutDugmeleri = [_durumDegistir, _ata, _tespitKaydet];
        _kalemler.SekmeEkle("Kategori (AI)", _ai);
        _kalemler.SekmeEkle("Belgeler", _belgeler);
        YerlesimiKur();
        // Veri gelmeden yetkiye bağlı alanlar (yönetici müdahalesi, teknisyen atama...) kısa süre de olsa görünmesin.
        _baslik.Text = "Yükleniyor...";
        _yerlesim.Visible = false;
        _kalemler.Visible = false;
        _bilgi.Visible = false;
        OlaylariBagla();
        Olay.DpiyeGoreBoyutla(this, 1260, 800);
        Load += (_, _) => Olay.OlcekleriUygula(this);
        Shown += (_, _) => Olay.Calistir(() => _presenter.YukleAsync(), "İş emri detayı yükleme");
    }

    /// <summary>Bir komut veriyi değiştirdiyse true; açan ekran listeyi yeniler.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Degisti { get; private set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ArizaTespiti => _tespit.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public decimal? TahminiUcret => _tahmini.EditValue is null or DBNull ? null : _tahmini.Value;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? KilitNedeni => _kilitNedeni.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? KalemKilitNedeni => _kalemler.KilitNedeni;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DurumGecisSecenegi? SeciliGecis =>
        _gecis.SelectedIndex > 0 && _gecis.SelectedIndex <= _gecisler.Count ? _gecisler[_gecis.SelectedIndex - 1] : null;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? YoneticiNedeni => _neden.Text;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IsEmriSonucu? TeslimSonucu =>
        _sonuc.SelectedIndex >= 0 && _sonuc.SelectedIndex < Sonuclar.Length ? Sonuclar[_sonuc.SelectedIndex].Sonuc : null;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MuayeneDegisikligi? Muayene =>
        _muayeneDegistir.Checked ? new MuayeneDegisikligi(_muayeneUcreti.Value, _muayeneAlinir.Checked) : null;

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

            _kalemler.Mesgul = value;
            _ai.Mesgul = value;
            UseWaitCursor = value;
        }
    }

    public void DetayiGoster(IsEmriDetayi detay, DetayEylemleri eylemler, IReadOnlyList<GecmisSatiri> gecmis)
    {
        _guncelleniyor = true;
        try
        {
            _yuklendi = true;
            _yerlesim.Visible = true;
            _kalemler.Visible = true;
            _bilgi.Visible = true;
            _baslik.Text = BaslikMetni(detay);
            _ozet.Text = $"{detay.MusteriAdSoyad}, {Gosterim.CihazTuruAdi(detay.CihazTuru)} {detay.CihazMarka} {detay.CihazModel}"
                + $"\nTeknisyen {detay.TeknisyenAdSoyad ?? "atanmadı"}, açılış {Gosterim.Tarih(detay.AcilisTarihi)}";
            _bilgi.Text = BilgiMetni(detay, eylemler.Ai);
            _kalemler.Goster(detay, eylemler, gecmis);
            _ai.Goster(detay, eylemler.Ai);
            _belgeler.Goster(detay);

            DurumPaneliniKur(detay, eylemler);
            AtamaPaneliniKur(detay, eylemler);
            TespitPaneliniKur(detay, eylemler);
        }
        finally
        {
            _guncelleniyor = false;
        }

        GecisAlanlariniGuncelle();
    }

    public void HataGoster(string mesaj)
    {
        Olay.Mesaj(this, mesaj, "Servis Takip", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        if (!_yuklendi)
        {
            DialogResult = DialogResult.Cancel; // yüklenemeyen iş emri için boş pencere bırakma
        }
    }

    public void UyariGoster(IReadOnlyList<string> uyarilar) =>
        Olay.Mesaj(this, string.Join(Environment.NewLine + Environment.NewLine, uyarilar), "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Information);

    public void DegisiklikYapildi() => Degisti = true;

    private static string BaslikMetni(IsEmriDetayi d)
    {
        var sonuc = d.Sonuc is { } s ? $" ({Sonuclar.First(x => x.Sonuc == s).Ad})" : string.Empty;
        return $"{TasarimSistemi.HtmlKacis(d.IsEmriNo)}    <size=12><color={TasarimSistemi.Hex(TasarimSistemi.DurumRengi(d.Durum))}>●</color> <color={TasarimSistemi.Hex(TasarimSistemi.Metin)}>{TasarimSistemi.HtmlKacis(Gosterim.DurumAdi(d.Durum) + sonuc)}</color></size>";
    }

    private static string BilgiMetni(IsEmriDetayi d, AiEylemleri ai)
    {
        var yazi = new StringBuilder();
        yazi.AppendLine($"Müşteri: {d.MusteriAdSoyad}  ({d.MusteriTelefon})");
        yazi.AppendLine($"Cihaz: {Gosterim.CihazTuruAdi(d.CihazTuru)} {d.CihazMarka} {d.CihazModel}");
        var kimlik = string.Join("  ", new[] { d.Imei1 is null ? null : "IMEI1: " + d.Imei1, d.Imei2 is null ? null : "IMEI2: " + d.Imei2, d.SeriNo is null ? null : "Seri: " + d.SeriNo }.Where(x => x is not null));
        if (kimlik.Length > 0)
        {
            yazi.AppendLine(kimlik);
        }

        yazi.AppendLine($"Açan: {d.OlusturanAdSoyad}");
        yazi.AppendLine($"Teslim: {Gosterim.Tarih(d.TeslimTarihi)}");
        yazi.AppendLine();
        yazi.AppendLine($"Şikayet: {d.ArizaSikayeti}");
        var oneri = ai.Kategoriler.FirstOrDefault(k => k.Id == d.AiOnerilenKategoriId)?.Ad;
        var onayli = ai.Kategoriler.FirstOrDefault(k => k.Id == d.OnayliKategoriId)?.Ad;
        yazi.AppendLine($"Kategori: {onayli ?? "onaylanmadı"}");
        yazi.AppendLine(Gosterim.AiDurumMetni(d.AiDurum, oneri));
        yazi.AppendLine($"Aksesuar: {d.Aksesuarlar ?? "-"}");
        yazi.AppendLine($"Ön durum: {d.OnDurum ?? "-"}");
        yazi.AppendLine($"Kilit/hesap onayı: {(d.KilitHesapOnayi ? "alındı" : "yok")}")
            .AppendLine($"Veri kaybı bilgilendirmesi: {(d.VeriKaybiOnayi ? "yapıldı" : "yok")}");
        if (d.OncekiIsEmriNo is not null)
        {
            yazi.AppendLine($"Önceki iş emri: {d.OncekiIsEmriNo}");
        }

        yazi.AppendLine();
        yazi.AppendLine($"Tahmini ücret: {(d.TahminiUcret is { } t ? Gosterim.Para(t) : "-")}");
        yazi.AppendLine($"Toplam: {Gosterim.Para(d.Toplam)}");
        yazi.AppendLine($"Ödenen: {Gosterim.Para(d.NetOdenen)}");
        yazi.AppendLine($"Bakiye: {Gosterim.Para(d.Bakiye)}");
        return yazi.ToString().TrimEnd();
    }

    private void DurumPaneliniKur(IsEmriDetayi detay, DetayEylemleri eylemler)
    {
        _gecisler = eylemler.Gecisler;
        _gecis.Properties.Items.Clear();
        _gecis.Properties.Items.Add(GecisSeciniz);
        _gecis.Properties.Items.AddRange(eylemler.Gecisler.Select(g => g.Baslik).ToArray());
        _gecis.SelectedIndex = 0;
        _neden.Text = string.Empty;
        _sonuc.SelectedIndex = -1;
        _muayeneDegistir.Checked = false;
        _muayeneUcreti.Value = detay.MuayeneUcreti;
        _muayeneAlinir.Checked = detay.MuayeneUcretiAlinir;
        _durumGrubu.Visibility = eylemler.Gecisler.Count > 0 ? LayoutVisibility.Always : LayoutVisibility.Never;
    }

    private void AtamaPaneliniKur(IsEmriDetayi detay, DetayEylemleri eylemler)
    {
        _atanabilirler = eylemler.AtanabilirTeknisyenler ?? [];
        _teknisyen.Properties.Items.Clear();
        _teknisyen.Properties.Items.Add(TeknisyenSeciniz);
        _teknisyen.Properties.Items.AddRange(_atanabilirler.Select(t => t.AdSoyad).ToArray());
        var mevcut = _atanabilirler.ToList().FindIndex(t => t.TeknisyenId == detay.TeknisyenId);
        _teknisyen.SelectedIndex = mevcut + 1; // bulunamazsa 0
        _atamaGrubu.Visibility = eylemler.AtanabilirTeknisyenler is null ? LayoutVisibility.Never : LayoutVisibility.Always;
    }

    private void TespitPaneliniKur(IsEmriDetayi detay, DetayEylemleri eylemler)
    {
        // Kullanıcı yazdıysa ve kaydetmediyse, durum değişince yeniden yükleme yazdığını ezmesin.
        var kirli = _yuklendiOnce && (_tespit.Text != _yuklenenTespit || TahminiUcret != _yuklenenTahmini);
        _yuklenenTespit = detay.ArizaTespiti ?? string.Empty;
        _yuklenenTahmini = detay.TahminiUcret;
        if (!kirli)
        {
            _tespit.Text = _yuklenenTespit;
            _tahmini.EditValue = detay.TahminiUcret;
        }

        _yuklendiOnce = true;
        _kilitNedeni.Text = string.Empty;
        _tespit.Properties.ReadOnly = !eylemler.TespitDuzenlenebilir;
        _tahmini.Properties.ReadOnly = !eylemler.TespitDuzenlenebilir;
        _tespitKaydet.Visible = eylemler.TespitDuzenlenebilir;
        _kilitNedeniOgesi.Visibility = eylemler.TespitKilitNedeniGerekli ? LayoutVisibility.Always : LayoutVisibility.Never;
        _tespitIpucuOgesi.Visibility = eylemler.TespitDuzenlenebilir || !eylemler.TespitIpucuGoster
            ? LayoutVisibility.Never
            : LayoutVisibility.Always;
        _tespitIpucu.Text = detay.Durum == IsEmriDurumu.Beklemede
            ? "Arıza tespiti, iş emri incelemeye alındıktan sonra girilir."
            : "Bu iş emrinde arıza tespiti düzenlenemez (yetki ya da kapanmış iş emri).";
    }

    private bool _yuklendiOnce;

    /// <summary>Seçilen geçişin istediği ek alanları göster (neden, sonuç, muayene).</summary>
    private void GecisAlanlariniGuncelle()
    {
        var g = SeciliGecis;
        Goster(_nedenOgesi, g?.NedenGerekli == true);
        Goster(_sonucOgesi, g?.SonucGerekli == true);
        var muayene = g?.MuayeneDegisebilir == true;
        Goster(_muayeneDegistirOgesi, muayene);
        Goster(_muayeneUcretiOgesi, muayene);
        Goster(_muayeneAlinirOgesi, muayene);
    }

    private static void Goster(LayoutControlItem oge, bool goster) =>
        oge.Visibility = goster ? LayoutVisibility.Always : LayoutVisibility.Never;

    private void OlaylariBagla()
    {
        _gecis.SelectedIndexChanged += (_, _) =>
        {
            if (!_guncelleniyor)
            {
                GecisAlanlariniGuncelle();
            }
        };
        _kalemler.ParcaEkleIstendi += (id, adet) => Olay.Calistir(() => _presenter.ParcaEkleAsync(id, adet), "Parça ekleme");
        _kalemler.ParcaKaldirIstendi += id => Olay.Calistir(() => _presenter.ParcaKaldirAsync(id), "Parça kaldırma");
        _kalemler.HizmetEkleIstendi += (id, ucret) => Olay.Calistir(() => _presenter.HizmetEkleAsync(id, ucret), "Hizmet ekleme");
        _kalemler.HizmetUcretiIstendi += (id, ucret) => Olay.Calistir(() => _presenter.HizmetUcretiDegistirAsync(id, ucret), "Hizmet ücreti değiştirme");
        _kalemler.HizmetKaldirIstendi += id => Olay.Calistir(() => _presenter.HizmetKaldirAsync(id), "Hizmet kaldırma");
        _kalemler.OdemeEkleIstendi += (tur, yontem, tutar, not) =>
            Olay.Calistir(() => _presenter.OdemeEkleAsync(tur, yontem, tutar, not), "Ödeme kaydı");
        _ai.AiOneriIstendi += () => Olay.Calistir(() => _presenter.AiOneriAlAsync(), "AI önerisi alma");
        _ai.KategoriOnayIstendi += id => Olay.Calistir(() => _presenter.KategoriOnaylaAsync(id), "Kategori onaylama");
        _durumDegistir.Click += (_, _) => Olay.Calistir(() => _presenter.DurumDegistirAsync(), "Durum değiştirme");
        _tespitKaydet.Click += (_, _) => Olay.Calistir(() => _presenter.TespitKaydetAsync(), "Arıza tespiti kaydı");
        _ata.Click += (_, _) =>
        {
            var sira = _teknisyen.SelectedIndex;
            if (sira <= 0 || sira > _atanabilirler.Count)
            {
                HataGoster("Teknisyen seçin.");
                return;
            }

            var id = _atanabilirler[sira - 1].TeknisyenId;
            Olay.Calistir(() => _presenter.TeknisyenAtaAsync(id), "Teknisyen atama");
        };
    }

    private void YerlesimiKur()
    {
        _baslik.Appearance.Font = new Font(_baslik.Appearance.Font.FontFamily, 15f, FontStyle.Bold);
        _bilgi.Properties.ReadOnly = true;
        _bilgi.Properties.ScrollBars = ScrollBars.Vertical;
        _gecis.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _sonuc.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _sonuc.Properties.Items.AddRange(Sonuclar.Select(s => s.Ad).ToArray());
        _teknisyen.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _neden.Properties.MaxLength = AlanSinirlari.DurumNedeni;
        _tespit.Properties.MaxLength = AlanSinirlari.ArizaTespiti;
        _kilitNedeni.Properties.MaxLength = AlanSinirlari.KilitNedeni;
        _kilitNedeni.Properties.NullValuePrompt = "Kapanmış iş emrini değiştirme nedeni";
        _kilitNedeni.Properties.NullValuePromptShowForEmptyValue = true;
        foreach (var para in new[] { _muayeneUcreti, _tahmini })
        {
            para.Properties.MinValue = 0;
            para.Properties.MaxValue = AlanSinirlari.EnCokPara;
            para.Properties.Increment = 50;
            para.Properties.Mask.EditMask = "n2";
            para.Properties.Mask.UseMaskAsDisplayFormat = true;
        }

        _tahmini.Properties.AllowNullInput = DefaultBoolean.True;
        _tahmini.EditValue = null;
        _tespitIpucu.Appearance.ForeColor = Color.DimGray;
        _tespitIpucu.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        SagPaneliKur();
        Controls.Add(_yerlesim);
        Controls.Add(SolPaneliKur());
        Controls.Add(UstPaneliKur());
        Controls.Add(AltPaneliKur());
    }

    private void SagPaneliKur()
    {
        _yerlesim.BeginUpdate();
        try
        {
            _yerlesim.Root.GroupBordersVisible = false;
            _yerlesim.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(10);

            _durumGrubu = _yerlesim.Root.AddGroup("Durum değiştir");
            Alan(_durumGrubu, "Yeni durum", _gecis);
            _nedenOgesi = Alan(_durumGrubu, "Neden (yönetici müdahalesi / bakiyeli teslim)", _neden);
            _nedenOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
            _nedenOgesi.MinSize = new Size(0, 60);
            _nedenOgesi.MaxSize = new Size(0, 90);
            _sonucOgesi = Alan(_durumGrubu, "Teslim sonucu", _sonuc);
            _muayeneDegistirOgesi = _durumGrubu.AddItem(string.Empty, _muayeneDegistir);
            _muayeneDegistirOgesi.TextVisible = false;
            _muayeneUcretiOgesi = Alan(_durumGrubu, "Muayene ücreti (₺)", _muayeneUcreti);
            _muayeneAlinirOgesi = _durumGrubu.AddItem(string.Empty, _muayeneAlinir);
            _muayeneAlinirOgesi.TextVisible = false;
            _durumGrubu.AddItem(string.Empty, _durumDegistir).TextVisible = false;

            _atamaGrubu = _yerlesim.Root.AddGroup("Teknisyen ata");
            Alan(_atamaGrubu, "Teknisyen", _teknisyen);
            _atamaGrubu.AddItem(string.Empty, _ata).TextVisible = false;

            _tespitGrubu = _yerlesim.Root.AddGroup("Arıza tespiti ve tahmini ücret");
            _tespitIpucuOgesi = _tespitGrubu.AddItem(string.Empty, _tespitIpucu);
            _tespitIpucuOgesi.TextVisible = false;
            var tespit = Alan(_tespitGrubu, "Tespit", _tespit);
            tespit.SizeConstraintsType = SizeConstraintsType.Custom;
            tespit.MinSize = new Size(0, 90);
            tespit.MaxSize = new Size(0, 140);
            Alan(_tespitGrubu, "Tahmini ücret (₺)", _tahmini);
            _kilitNedeniOgesi = Alan(_tespitGrubu, "Kilit nedeni", _kilitNedeni);
            _tespitGrubu.AddItem(string.Empty, _tespitKaydet).TextVisible = false;
        }
        finally
        {
            _yerlesim.EndUpdate();
        }
    }

    private static LayoutControlItem Alan(LayoutControlGroup grup, string baslik, Control kontrol)
    {
        var oge = grup.AddItem(baslik, kontrol);
        oge.TextLocation = DevExpress.Utils.Locations.Top;
        return oge;
    }

    private Control UstPaneliKur()
    {
        var panel = new PanelControl { Dock = DockStyle.Top, Height = 80, Tag = new Boyut(Yukseklik: 80), BorderStyle = BorderStyles.NoBorder };
        _baslik.Tag = new Boyut(X: 10, Y: 6);
        _ozet.Tag = new Boyut(X: 10, Y: 36);
        panel.Controls.AddRange([_baslik, _ozet]);
        return panel;
    }

    private Control SolPaneliKur()
    {
        var kok = new PanelControl { Dock = DockStyle.Left, Width = 660, Tag = new Boyut(Genislik: 660), BorderStyle = BorderStyles.NoBorder };
        _bilgi.Height = 290;
        _bilgi.Tag = new Boyut(Yukseklik: 290);

        kok.Controls.Add(_kalemler);
        kok.Controls.Add(_bilgi);
        return kok;
    }

    private Control AltPaneliKur()
    {
        var panel = new PanelControl { Dock = DockStyle.Bottom, Height = 52, Tag = new Boyut(Yukseklik: 52), BorderStyle = BorderStyles.NoBorder };
        _kapat.Tag = new Boyut(110, 34, 10, 8);
        panel.Controls.Add(_kapat);
        return panel;
    }
}
