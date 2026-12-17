using DevExpress.LookAndFeel;
using System.Drawing;
using System.Reflection;
using DevExpress.XtraEditors;

namespace ServisTakip.UI.Ekranlar;

/// <summary>Tüm ekranlar için ortak DevExpress ayarları (DPI ve tema); uygulama ve ekran araçları aynı yerden çağırır.</summary>
public static class GorunumAyarlari
{
    /// <summary>Hiçbir form oluşturulmadan ve <c>ApplicationConfiguration.Initialize()</c> öncesinde çağrılmalıdır.</summary>
    public static void DpiBelirle() => WindowsFormsSettings.SetPerMonitorDpiAware();

    public static void TemaUygula() => UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXICompact);

    private static readonly Lazy<Icon?> Simge = new(SimgeyiYukle);

    /// <summary>Pencere ve görev çubuğu simgesini ayarlar (uygulama simgesi exe'ye ve derlemeye gömülüdür).</summary>
    public static void SimgeUygula(Form form)
    {
        ArgumentNullException.ThrowIfNull(form);
        if (Simge.Value is { } simge)
        {
            form.Icon = simge;
        }
    }

    private static Icon? SimgeyiYukle()
    {
        using var akim = typeof(GorunumAyarlari).Assembly.GetManifestResourceStream("app.ico");
        return akim is null ? null : new Icon(akim);
    }
}
