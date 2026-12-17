using System.Data;
using System.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using ServisTakip.Application.Raporlar;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// <see cref="RaporTablosu"/>'nu DevExpress raporuna çizer (R5): başlık, tarih aralığı, her sayfada tekrarlanan sütun başlığı,
/// satırlar ve özet. Rapor kodla kurulur; içerik kararı <see cref="RaporTablolari"/>'ndadır.
/// </summary>
internal static class TabloRaporu
{
    private const int SayfaGenisligi = 727; // A4, 50'şer birim kenar boşluğu (1/100 inç)
    private const string Yazitipi = "Segoe UI";
    private const string KolonAdi = "k";

    public static XtraReport Olustur(RaporTablosu tablo)
    {
        ArgumentNullException.ThrowIfNull(tablo);

        var veri = new DataTable();
        for (var i = 0; i < tablo.Kolonlar.Count; i++)
        {
            veri.Columns.Add(KolonAdi + i, typeof(string));
        }

        foreach (var satir in tablo.Satirlar)
        {
            veri.Rows.Add([.. satir.Cast<object>()]);
        }

        var rapor = new XtraReport
        {
            PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4,
            Margins = new Margins(50, 50, 50, 50),
            Name = tablo.Baslik,
            DisplayName = tablo.Baslik,
            DataSource = veri,
        };
        rapor.Bands.Add(UstBant(tablo));
        rapor.Bands.Add(BaslikBandi(tablo));
        rapor.Bands.Add(SatirBandi(tablo));
        rapor.Bands.Add(AltBant(tablo));
        return rapor;
    }

    public static void Onizle(RaporTablosu tablo)
    {
        using var rapor = Olustur(tablo);
        using var arac = new ReportPrintTool(rapor);
        Olay.Modal(() =>
        {
            arac.ShowPreviewDialog();
            return 0;
        });
    }

    private static ReportHeaderBand UstBant(RaporTablosu tablo)
    {
        var bant = new ReportHeaderBand { HeightF = 80 };
        bant.Controls.Add(Etiket(tablo.Baslik, 0, 0, SayfaGenisligi, 40, 20, FontStyle.Bold));
        var aralik = Etiket($"Tarih aralığı: {tablo.AraBaslik}", 0, 40, SayfaGenisligi, 24, 11);
        aralik.ForeColor = Color.DimGray;
        bant.Controls.Add(aralik);
        return bant;
    }

    private static PageHeaderBand BaslikBandi(RaporTablosu tablo)
    {
        var genislik = (float)SayfaGenisligi / tablo.Kolonlar.Count;
        var satir = new XRTableRow { HeightF = 30 };
        foreach (var kolon in tablo.Kolonlar)
        {
            satir.Cells.Add(new XRTableCell
            {
                Text = kolon,
                WidthF = genislik,
                BackColor = Color.FromArgb(232, 238, 246),
                Font = new Font(Yazitipi, 10, FontStyle.Bold),
                Padding = new PaddingInfo(6, 6, 4, 4),
                Borders = BorderSide.Bottom,
            });
        }

        var xrTablo = new XRTable { WidthF = SayfaGenisligi, LocationF = new PointF(0, 0) };
        xrTablo.Rows.Add(satir);
        var bant = new PageHeaderBand { HeightF = 30 };
        bant.Controls.Add(xrTablo);
        return bant;
    }

    private static DetailBand SatirBandi(RaporTablosu tablo)
    {
        var genislik = (float)SayfaGenisligi / tablo.Kolonlar.Count;
        var satir = new XRTableRow { HeightF = 26 };
        for (var i = 0; i < tablo.Kolonlar.Count; i++)
        {
            var hucre = new XRTableCell
            {
                WidthF = genislik,
                Font = new Font(Yazitipi, 10),
                Padding = new PaddingInfo(6, 6, 3, 3),
                CanGrow = true,
                WordWrap = true,
            };
            hucre.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", $"[{KolonAdi}{i}]"));
            satir.Cells.Add(hucre);
        }

        var xrTablo = new XRTable { WidthF = SayfaGenisligi, LocationF = new PointF(0, 0) };
        xrTablo.Rows.Add(satir);
        var bant = new DetailBand { HeightF = 26 };
        bant.Controls.Add(xrTablo);
        return bant;
    }

    private static ReportFooterBand AltBant(RaporTablosu tablo)
    {
        var bant = new ReportFooterBand { HeightF = 30 + (tablo.Ozet.Count * 28) };
        var y = 16f;
        foreach (var satir in tablo.Ozet)
        {
            bant.Controls.Add(Etiket(satir, 0, y, SayfaGenisligi, 24, 11, FontStyle.Bold));
            y += 28;
        }

        return bant;
    }

    private static XRLabel Etiket(string metin, float x, float y, float genislik, float yukseklik, float punto, FontStyle stil = FontStyle.Regular) => new()
    {
        Text = metin,
        LocationF = new PointF(x, y),
        SizeF = new SizeF(genislik, yukseklik),
        Font = new Font(Yazitipi, punto, stil),
        Borders = BorderSide.None,
    };
}
