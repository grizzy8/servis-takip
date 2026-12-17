using System.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using ServisTakip.Application.Belgeler;

namespace ServisTakip.UI.Ekranlar;

/// <summary>
/// <see cref="BelgeVerisi"/> içeriğini DevExpress raporuna çizer (R5: rapor aracıyla önizleme ve yazdırma). İçerik
/// kararı <see cref="BelgeHazirlayici"/>'dadır; burada yalnızca yerleşim vardır. Rapor kodla kurulur (tasarımcı dosyası yok).
/// </summary>
internal static class BelgeRaporu
{
    private const int SayfaGenisligi = 727; // A4, 50'şer birim kenar boşluğu (1/100 inç)
    private const int EtiketGenisligi = 220;
    private const string Yazitipi = "Segoe UI";

    public static XtraReport Olustur(BelgeVerisi belge)
    {
        ArgumentNullException.ThrowIfNull(belge);

        var rapor = new XtraReport
        {
            PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4,
            Margins = new Margins(50, 50, 50, 50),
            Name = belge.Baslik,
            DisplayName = $"{belge.Baslik} {belge.BelgeNo}",
        };
        rapor.Bands.Add(UstBant(belge));
        rapor.Bands.Add(GovdeBandi(belge));
        rapor.Bands.Add(AltBant(belge));
        return rapor;
    }

    /// <summary>Önizleme penceresini açar; kapatılana kadar bekler.</summary>
    public static void Onizle(BelgeVerisi belge, IWin32Window? sahip)
    {
        using var rapor = Olustur(belge);
        using var arac = new ReportPrintTool(rapor);
        Olay.Modal(() =>
        {
            arac.ShowPreviewDialog();
            return 0;
        });
    }

    private static ReportHeaderBand UstBant(BelgeVerisi belge)
    {
        var baslik = Etiket(belge.Baslik, 0, 0, SayfaGenisligi, 40, 20, FontStyle.Bold);
        var no = Etiket($"No: {belge.BelgeNo}     Tarih: {belge.Tarih}", 0, 40, SayfaGenisligi, 24, 11);
        no.ForeColor = Color.DimGray;
        var bant = new ReportHeaderBand { HeightF = 80 };
        bant.Controls.AddRange([baslik, no]);
        return bant;
    }

    private static DetailBand GovdeBandi(BelgeVerisi belge)
    {
        var tablo = new XRTable { WidthF = SayfaGenisligi, LocationF = new PointF(0, 0), Borders = BorderSide.None };
        foreach (var bolum in belge.Bolumler)
        {
            tablo.Rows.Add(BolumBasligi(bolum.Baslik));
            foreach (var satir in bolum.Satirlar)
            {
                tablo.Rows.Add(DegerSatiri(satir.Etiket, satir.Deger));
            }
        }

        var bant = new DetailBand { HeightF = tablo.HeightF, KeepTogether = false };
        bant.Controls.Add(tablo);
        return bant;
    }

    private static ReportFooterBand AltBant(BelgeVerisi belge)
    {
        var bant = new ReportFooterBand { HeightF = 160 };
        var y = 16f;
        foreach (var not in belge.Notlar)
        {
            var etiket = Etiket(not, 0, y, SayfaGenisligi, 36, 9);
            etiket.ForeColor = Color.DimGray;
            etiket.WordWrap = true;
            bant.Controls.Add(etiket);
            y += 36;
        }

        y += 24;
        var genislik = SayfaGenisligi / Math.Max(1, belge.ImzaAlanlari.Count);
        for (var i = 0; i < belge.ImzaAlanlari.Count; i++)
        {
            var x = i * genislik;
            bant.Controls.Add(new XRLine { LocationF = new PointF(x + 10, y + 40), SizeF = new SizeF(genislik - 40, 2) });
            bant.Controls.Add(Etiket(belge.ImzaAlanlari[i], x + 10, y + 46, genislik - 40, 24, 10));
        }

        bant.HeightF = y + 90;
        return bant;
    }

    private static XRTableRow BolumBasligi(string baslik)
    {
        var satir = new XRTableRow { HeightF = 30 };
        var hucre = new XRTableCell
        {
            Text = baslik,
            WidthF = SayfaGenisligi,
            BackColor = Color.FromArgb(232, 238, 246),
            Font = new Font(Yazitipi, 11, FontStyle.Bold),
            Padding = new PaddingInfo(6, 6, 4, 4),
            Borders = BorderSide.Bottom,
        };
        satir.Cells.Add(hucre);
        return satir;
    }

    private static XRTableRow DegerSatiri(string etiket, string deger)
    {
        var satir = new XRTableRow { HeightF = 26 };
        satir.Cells.Add(new XRTableCell
        {
            Text = etiket,
            WidthF = EtiketGenisligi,
            ForeColor = Color.DimGray,
            Font = new Font(Yazitipi, 10),
            Padding = new PaddingInfo(6, 6, 3, 3),
        });
        satir.Cells.Add(new XRTableCell
        {
            Text = deger,
            WidthF = SayfaGenisligi - EtiketGenisligi,
            Font = new Font(Yazitipi, 10),
            Padding = new PaddingInfo(6, 6, 3, 3),
            CanGrow = true,
            WordWrap = true,
        });
        return satir;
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
