using System.Drawing.Drawing2D;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using ServisTakip.Domain.Enums;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// Uygulamanın görsel dili: sakin, düz yüzeyli, ince çizgili, tek vurgu renkli bir iş uygulaması (Linear'ın
/// ürün tasarım ilkelerinden esinlenen açık tema). Renk, yazı ve ortak bileşen biçimleri yalnızca burada tanımlanır;
/// ekranlar buradaki yardımcıları çağırır. Düğmeler DevExpress'in kendi denetimidir (özel çizim yok), bu yüzden klavye
/// odağı, erişilebilirlik ve devre dışı davranışı korunur.
/// </summary>
public static class TasarimSistemi
{
    // Tek vurgu rengi: yalnızca birincil düğme, seçili öğe ve odak.
    public static readonly Color Vurgu = Color.FromArgb(27, 107, 122);        // #1B6B7A petrol
    public static readonly Color VurguUzerinde = Color.FromArgb(21, 90, 104); // #155A68
    public static readonly Color VurguBasili = Color.FromArgb(16, 72, 85);    // #104855
    public static readonly Color VurguAcik = Color.FromArgb(232, 242, 244);   // #E8F2F4

    // Yüzeyler ve çizgiler (düz; gölge yok)
    public static readonly Color Zemin = Color.White;
    public static readonly Color Yuzey = Color.FromArgb(247, 248, 248);       // #F7F8F8
    public static readonly Color Cizgi = Color.FromArgb(230, 232, 235);       // #E6E8EB
    public static readonly Color CizgiGuclu = Color.FromArgb(208, 214, 224);  // #D0D6E0

    // Metin hiyerarşisi
    public static readonly Color Metin = Color.FromArgb(15, 16, 17);          // #0F1011
    public static readonly Color MetinIkincil = Color.FromArgb(98, 102, 109); // #62666D
    public static readonly Color MetinSoluk = Color.FromArgb(138, 143, 152);  // #8A8F98

    public static readonly Color TehlikeMetin = Color.FromArgb(180, 35, 24);  // #B42318
    public static readonly Color TehlikeAcik = Color.FromArgb(254, 243, 242); // #FEF3F2
    public static readonly Color BakiyeMetin = Color.FromArgb(181, 71, 8);    // #B54708 (ödenmemiş tutar)

    public const string YaziAilesi = "Segoe UI";
    public const string YaziAilesiKalin = "Segoe UI Semibold";

    public static Font Yazi(float punto = 9.5f, bool kalin = false) =>
        new(kalin ? YaziAilesiKalin : YaziAilesi, punto, FontStyle.Regular, GraphicsUnit.Point);

    /// <summary>Durumun nokta rengi. Anlam yalnızca renge bırakılmaz: durumun adı her zaman yanında yazılıdır.</summary>
    public static Color DurumRengi(IsEmriDurumu durum) => durum switch
    {
        IsEmriDurumu.Beklemede => Color.FromArgb(138, 143, 152),
        IsEmriDurumu.Incelemede => Color.FromArgb(46, 125, 214),
        IsEmriDurumu.OnayBekliyor => Color.FromArgb(217, 154, 0),
        IsEmriDurumu.Onarimda => Vurgu,
        IsEmriDurumu.ParcaBekliyor => Color.FromArgb(224, 112, 36),
        IsEmriDurumu.Hazir => Color.FromArgb(39, 166, 68),
        IsEmriDurumu.TeslimEdildi => Color.FromArgb(98, 102, 109),
        IsEmriDurumu.Onarilamadi => Color.FromArgb(214, 69, 65),
        IsEmriDurumu.Iptal => Color.FromArgb(180, 184, 191),
        _ => MetinSoluk,
    };

    /// <summary>DevExpress'in HTML etiketlerinde (&lt;b&gt;, &lt;color&gt;) güvenle gösterilecek metin: yalnızca &amp; &lt; &gt; kaçırılır (Türkçe harfler olduğu gibi kalır).</summary>
    public static string HtmlKacis(string metin) =>
        metin.Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal).Replace(">", "&gt;", StringComparison.Ordinal);

    /// <summary>"#RRGGBB" biçiminde renk (HTML etiketleri için).</summary>
    public static string Hex(Color renk) => $"#{renk.R:X2}{renk.G:X2}{renk.B:X2}";

    // ---- Düğmeler ----

    /// <summary>Sayfadaki ana işlem (vurgu rengi). Bir alanda tek birincil düğme olmalı.</summary>
    public static void Birincil(SimpleButton dugme, string? simge = null)
    {
        Temel(dugme, simge, SimgeRengi.Beyaz, kalin: true);
        Renkle(dugme.Appearance, Vurgu, Color.White, Vurgu);
        Renkle(dugme.AppearanceHovered, VurguUzerinde, Color.White, VurguUzerinde);
        Renkle(dugme.AppearancePressed, VurguBasili, Color.White, VurguBasili);
        Renkle(dugme.AppearanceDisabled, Color.FromArgb(190, 214, 219), Color.White, Color.FromArgb(190, 214, 219));
    }

    /// <summary>
    /// Diğer işlemler: renk ve yazı tipi DevExpress temasının varsayılanında bırakılır. Giriş kutularıyla aynı yuvarlak köşe
    /// ve ince kenar ailesindedir; hover, basılı ve devre dışı hâlleri temanın kendisinden gelir.
    /// </summary>
    public static void Ikincil(SimpleButton dugme, string? simge = null)
    {
        dugme.Cursor = Cursors.Hand;
        if (simge is not null)
        {
            dugme.ImageOptions.SvgImage = Simgeler.Al(simge, SimgeRengi.Varsayilan);
            dugme.ImageOptions.SvgImageSize = new Size(16, 16);
        }
    }

    /// <summary>Geri alması zor işlem (pasifleştirme): ikincil görünüm, yalnızca metin kırmızı.</summary>
    public static void Tehlike(SimpleButton dugme, string? simge = null)
    {
        Ikincil(dugme, simge);
        foreach (var hal in new[] { dugme.Appearance, dugme.AppearanceHovered, dugme.AppearancePressed })
        {
            hal.ForeColor = TehlikeMetin;
            hal.Options.UseForeColor = true;
        }
    }

    private static void Temel(SimpleButton dugme, string? simge, SimgeRengi renk, bool kalin)
    {
        dugme.Cursor = Cursors.Hand;
        dugme.Appearance.Font = Yazi(9f, kalin);
        dugme.Appearance.Options.UseFont = true;
        if (simge is null)
        {
            return;
        }

        dugme.ImageOptions.SvgImage = Simgeler.Al(simge, renk);
        dugme.ImageOptions.SvgImageSize = new Size(16, 16);
    }

    /// <summary>
    /// Bir pencere ya da sayfadaki henüz biçimlenmemiş düğmeleri, metinlerine göre birincil / ikincil / tehlike olarak
    /// biçimler. Böylece her ekran düğmelerini tek tek biçimlemek zorunda kalmaz; hiyerarşi tek tabloda görülür.
    /// </summary>
    public static void DugmeleriBicimle(Control kok)
    {
        foreach (Control c in kok.Controls)
        {
            if (c is SimpleButton b && b.Cursor != Cursors.Hand)
            {
                DugmeyiMetneGoreBicimle(b);
            }

            DugmeleriBicimle(c);
        }
    }

    private static void DugmeyiMetneGoreBicimle(SimpleButton b)
    {
        switch (b.Text)
        {
            // Her ekranda tek dolgulu (birincil) düğme: sayfanın asıl işlemi. Diğerleri ikincil; simge yalnızca gezinmede.
            case "Yeni İş Emri" or "Yeni Müşteri" or "Yeni Hizmet" or "Yeni Kullanıcı" or "Yeni Parça"
                or "İş Emri Aç" or "Kaydet" or "Tamam" or "Durumu Değiştir" or "Raporla" or "Giriş Yap":
                Birincil(b); break;
            case "Seçili Parçayı Kaldır" or "Seçiliyi Kaldır": Tehlike(b); break;
            case { } ad when ad.EndsWith("Pasifleştir", StringComparison.Ordinal): Tehlike(b); break;
            default: Ikincil(b); break;
        }
    }

    private static void Renkle(DevExpress.Utils.AppearanceObject a, Color zemin, Color metin, Color kenar)
    {
        a.BackColor = zemin;
        a.ForeColor = metin;
        a.BorderColor = kenar;
        a.Options.UseBackColor = true;
        a.Options.UseForeColor = true;
        a.Options.UseBorderColor = true;
    }

    // ---- Tablo ----

    /// <summary>Tüm tablolara ortak görünüm: ince yatay çizgi, sade başlık, yumuşak seçim rengi.</summary>
    public static void GridStilUygula(DevExpress.XtraGrid.GridControl grid, GridView gorunum)
    {
        gorunum.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        gorunum.OptionsView.ShowHorizontalLines = DefaultBoolean.True;
        gorunum.OptionsView.EnableAppearanceEvenRow = false;
        gorunum.OptionsView.EnableAppearanceOddRow = false;
        gorunum.OptionsSelection.EnableAppearanceHideSelection = false;
        gorunum.OptionsSelection.EnableAppearanceHotTrackedRow = DefaultBoolean.True;
        gorunum.FocusRectStyle = DrawFocusRectStyle.None;

        Alan(gorunum.Appearance.HeaderPanel, Yuzey, MetinIkincil, Yazi(9f, kalin: true));
        Alan(gorunum.Appearance.Row, Zemin, Metin, Yazi(9.5f));
        Alan(gorunum.Appearance.FocusedRow, VurguAcik, Metin, null);
        Alan(gorunum.Appearance.SelectedRow, VurguAcik, Metin, null);
        Alan(gorunum.Appearance.HideSelectionRow, VurguAcik, Metin, null);
        Alan(gorunum.Appearance.HotTrackedRow, Yuzey, Metin, null);
        Alan(gorunum.Appearance.Empty, Zemin, MetinSoluk, null);
        gorunum.Appearance.HorzLine.BackColor = Cizgi;
        gorunum.Appearance.HorzLine.Options.UseBackColor = true;

        // Satır yüksekliği piksel olarak verilir; gerçek ekran ölçeğine pencere açılınca uyarlanır.
        grid.HandleCreated += (_, _) =>
        {
            gorunum.RowHeight = Olay.Px(grid, 34);
            gorunum.ColumnPanelRowHeight = Olay.Px(grid, 32);
        };
    }

    private static void Alan(DevExpress.Utils.AppearanceObject a, Color zemin, Color metin, Font? yazi)
    {
        a.BackColor = zemin;
        a.ForeColor = metin;
        a.Options.UseBackColor = true;
        a.Options.UseForeColor = true;
        if (yazi is not null)
        {
            a.Font = yazi;
            a.Options.UseFont = true;
        }
    }

    /// <summary>Kolonu hizalar; tutar sütunları sağa yaslanır, başlık da aynı yöne gelir.</summary>
    public static void KolonHizala(GridView gorunum, string alan, HorzAlignment hiza, bool kalin = false, Color? renk = null)
    {
        var kolon = gorunum.Columns[alan];
        if (kolon is null)
        {
            return;
        }

        kolon.AppearanceCell.TextOptions.HAlignment = hiza;
        kolon.AppearanceHeader.TextOptions.HAlignment = hiza;
        kolon.AppearanceCell.Options.UseTextOptions = true;
        kolon.AppearanceHeader.Options.UseTextOptions = true;
        if (kalin)
        {
            kolon.AppearanceCell.Font = Yazi(9.5f, kalin: true);
            kolon.AppearanceCell.Options.UseFont = true;
        }

        if (renk is { } r)
        {
            kolon.AppearanceCell.ForeColor = r;
            kolon.AppearanceCell.Options.UseForeColor = true;
        }
    }

    /// <summary>Tablo hücresine "renkli nokta + durum adı" çizer. Satır rengi (seçili, üzerinde) korunur.</summary>
    public static void DurumHucresiCiz(RowCellCustomDrawEventArgs e, IsEmriDurumu durum, string metin)
    {
        e.Appearance.DrawBackground(e.Cache, e.Bounds);
        var olcek = e.Graphics.DpiX / 96f;
        var cap = (int)Math.Round(8 * olcek);
        var sol = e.Bounds.Left + (int)Math.Round(8 * olcek);
        var eskiMod = e.Graphics.SmoothingMode;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var firca = new SolidBrush(DurumRengi(durum)))
        {
            e.Graphics.FillEllipse(firca, sol, e.Bounds.Top + (e.Bounds.Height - cap) / 2, cap, cap);
        }

        e.Graphics.SmoothingMode = eskiMod;
        var metinAlani = new Rectangle(sol + cap + (int)Math.Round(7 * olcek), e.Bounds.Top, e.Bounds.Right - sol - cap - (int)Math.Round(9 * olcek), e.Bounds.Height);
        e.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        e.Appearance.TextOptions.HAlignment = HorzAlignment.Near;
        e.Appearance.DrawString(e.Cache, metin, metinAlani);
        e.Handled = true;
    }

    // ---- Küçük bileşenler ----

    /// <summary>Ad soyaddan 1-2 harflik baş harfler.</summary>
    public static string BasHarfler(string? adSoyad)
    {
        var tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
        var parcalar = (adSoyad ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parcalar.Length switch
        {
            0 => "?",
            1 => parcalar[0][..1].ToUpper(tr),
            _ => string.Concat(parcalar[0][..1].ToUpper(tr), parcalar[^1][..1].ToUpper(tr)),
        };
    }

    /// <summary>Yuvarlak, açık vurgu zeminli, baş harfli kullanıcı göstergesi.</summary>
    public sealed class Avatar : Control
    {
        private readonly string _harfler;

        public Avatar(string adSoyad)
        {
            _harfler = BasHarfler(adSoyad);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? Zemin);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var firca = new SolidBrush(VurguAcik))
            {
                e.Graphics.FillEllipse(firca, 0, 0, Width - 1, Height - 1);
            }

            // Yazı boyutu kutuya oranlanır (piksel → punto), böylece her ekran ölçeğinde orantılı kalır.
            using var yazi = new Font(YaziAilesiKalin, Math.Max(7.5f, Height * 0.34f * 72f / DeviceDpi), FontStyle.Regular, GraphicsUnit.Point);
            TextRenderer.DrawText(e.Graphics, _harfler, yazi, ClientRectangle, Vurgu, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}
