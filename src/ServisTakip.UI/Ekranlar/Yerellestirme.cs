using System.Globalization;
using DevExpress.Utils.UI.Localization;
using DevExpress.XtraBars.Localization;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;
using DevExpress.XtraPrinting.Localization;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// Uygulamayı Türkçeleştirir: kültür <c>tr-TR</c> olur (ay/gün adları, sayı ve tarih biçimi) ve DevExpress'in
/// yerleşik İngilizce metinleri <see cref="TurkceMetinler"/> sözlüklerinden gelir. DevExpress Türkçe kaynak
/// dosyası yayımlamadığı için çeviri bu sınıftadır. Hiçbir form oluşturulmadan önce çağrılmalıdır.
/// </summary>
public static class Yerellestirme
{
    public static void Uygula()
    {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = tr;
        CultureInfo.DefaultThreadCurrentUICulture = tr;
        CultureInfo.CurrentCulture = tr;
        CultureInfo.CurrentUICulture = tr;

        Localizer.Active = new EditorlerTr();
        GridLocalizer.Active = new TabloTr();
        FilterPanelLocalizer.Active = new SuzgecPaneliTr();
        BarLocalizer.Active = new CubuklarTr();
        UtilsUILocalizer.Active = new YardimciTr();
        PreviewLocalizer.Active = new OnizlemeTr();
    }

    private static string? Ara(IReadOnlyDictionary<string, string> sozluk, object kimlik) =>
        sozluk.TryGetValue(kimlik.ToString()!, out var metin) ? metin : null;

    private sealed class EditorlerTr : Localizer
    {
        public override string GetLocalizedString(StringId id) => Ara(TurkceMetinler.Editors, id) ?? base.GetLocalizedString(id);
    }

    private sealed class TabloTr : GridLocalizer
    {
        public override string GetLocalizedString(GridStringId id) => Ara(TurkceMetinler.Grid, id) ?? base.GetLocalizedString(id);
    }

    private sealed class SuzgecPaneliTr : FilterPanelLocalizer
    {
        public override string GetLocalizedString(FilterPanelLocalizerStringId id) => Ara(TurkceMetinler.Panel, id) ?? base.GetLocalizedString(id);
    }

    private sealed class CubuklarTr : BarLocalizer
    {
        public override string GetLocalizedString(BarString id) => Ara(TurkceMetinler.Bars, id) ?? base.GetLocalizedString(id);
    }

    private sealed class YardimciTr : UtilsUILocalizer
    {
        public override string GetLocalizedString(UtilsUIStringId id) => Ara(TurkceMetinler.Utils, id) ?? base.GetLocalizedString(id);
    }

    private sealed class OnizlemeTr : PreviewLocalizer
    {
        public override string GetLocalizedString(PreviewStringId id) => Ara(TurkceMetinler.Preview, id) ?? base.GetLocalizedString(id);
    }
}
