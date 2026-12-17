using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;

namespace ServisTakip.UI.Ekranlar;

/// <summary>Tüm ekranlar için ortak DevExpress ayarları (DPI ve tema); uygulama ve ekran araçları aynı yerden çağırır.</summary>
public static class GorunumAyarlari
{
    /// <summary>Hiçbir form oluşturulmadan ve <c>ApplicationConfiguration.Initialize()</c> öncesinde çağrılmalıdır.</summary>
    public static void DpiBelirle() => WindowsFormsSettings.SetPerMonitorDpiAware();

    public static void TemaUygula() => UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXICompact);
}
