using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;

namespace YapiStok.UI.Raporlar;

/// <summary>
/// Raporların ortak atası: A4 kâğıt, başlık, tablo satırı çizme, önizleme.
/// Ölçüler DevExpress'in varsayılan birimiyledir: 1/100 inç (100 = 2,54 cm).
/// </summary>
public abstract class TemelRapor : XtraReport
{
    protected const float Genislik = 740; // A4 827 birim, iki yandan 40'ar kenar boşluğu
    protected const float SatirYuksekligi = 26;

    protected ReportHeaderBand Ust { get; } = new();
    protected DetailBand Satirlar { get; } = new() { HeightF = SatirYuksekligi };
    protected ReportFooterBand Alt { get; } = new();

    protected TemelRapor(string baslik)
    {
        PaperKind = DXPaperKind.A4;
        Margins = new DXMargins(40, 40, 40, 40);
        DisplayName = baslik;
        Font = new DXFont("Segoe UI", 9.5f);
        Bands.AddRange([new TopMarginBand(), Ust, Satirlar, Alt, new BottomMarginBand()]);
        Yazi(Ust, baslik, 0, 0, Genislik, 40, 18, kalin: true);
    }

    /// <summary>Tam ekran önizleme açar; buradan yazdırılır ya da PDF/Excel olarak kaydedilir.</summary>
    public void Goster()
    {
        using var arac = new ReportPrintTool(this);
        var pencere = arac.PreviewRibbonForm;
        pencere.SaveState = false; // son kapatıldığı boyutu hatırlamasın
        pencere.Load += (_, _) => pencere.WindowState = FormWindowState.Maximized;
        arac.ShowRibbonPreviewDialog();
    }

    protected static XRLabel Yazi(Band bant, string metin, float x, float y, float genislik, float yukseklik = 22,
                                  float punto = 9.5f, bool kalin = false, bool saga = false)
    {
        var yazi = new XRLabel
        {
            Text = metin,
            BoundsF = new RectangleF(x, y, genislik, yukseklik),
            Font = new DXFont("Segoe UI", punto, kalin ? DXFontStyle.Bold : DXFontStyle.Regular),
            TextAlignment = saga ? TextAlignment.MiddleRight : TextAlignment.MiddleLeft,
            CanGrow = false,
            Padding = new PaddingInfo(3, 3, 0, 0)
        };
        bant.Controls.Add(yazi);
        return yazi;
    }

    /// <summary>Bir tablo sütunu: başlığı verilen banda, verisi (alan adına bağlı) ayrıntı bandına yazılır.</summary>
    protected void Sutun(Band baslikBandi, float baslikY, string baslik, string alan, float x, float genislik, string? bicim = null)
    {
        bool saga = bicim is not null;
        var ust = Yazi(baslikBandi, baslik, x, baslikY, genislik, SatirYuksekligi, kalin: true, saga: saga);
        ust.Borders = BorderSide.Bottom;
        var hucre = Yazi(Satirlar, "", x, 0, genislik, SatirYuksekligi, saga: saga);
        hucre.ExpressionBindings.Add(new ExpressionBinding("Text", $"[{alan}]"));
        if (bicim is not null) hucre.TextFormatString = "{0:" + bicim + "}";
    }
}
