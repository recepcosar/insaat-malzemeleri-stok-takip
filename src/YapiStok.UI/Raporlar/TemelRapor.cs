using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;

namespace YapiStok.UI.Raporlar;

/// <summary>Raporların ortak atası: A4 kâğıt, başlık, tablo satırı çizme.</summary>
public abstract class TemelRapor : XtraReport
{
    protected const float Genislik = 1900; // 0,1 mm: A4 (2100) − kenar boşlukları
    protected const float SatirYuksekligi = 65;

    protected ReportHeaderBand Ust { get; } = new();
    protected DetailBand Satirlar { get; } = new() { HeightF = SatirYuksekligi };
    protected ReportFooterBand Alt { get; } = new();

    protected TemelRapor(string baslik)
    {
        ReportUnit = ReportUnit.TenthsOfAMillimeter;
        PaperKind = DXPaperKind.A4;
        Margins = new DXMargins(100, 100, 100, 100);
        DisplayName = baslik;
        Font = new DXFont("Segoe UI", 9.5f);
        Bands.AddRange([new TopMarginBand(), Ust, Satirlar, Alt, new BottomMarginBand()]);
        Yazi(Ust, baslik, 0, 0, Genislik, 100, 18, kalin: true);
    }

    protected static XRLabel Yazi(Band bant, string metin, float x, float y, float genislik, float yukseklik = 55,
                                  float punto = 9.5f, bool kalin = false, bool saga = false)
    {
        var yazi = new XRLabel
        {
            Text = metin,
            BoundsF = new RectangleF(x, y, genislik, yukseklik),
            Font = new DXFont("Segoe UI", punto, kalin ? DXFontStyle.Bold : DXFontStyle.Regular),
            TextAlignment = saga ? TextAlignment.MiddleRight : TextAlignment.MiddleLeft,
            CanGrow = false,
            Padding = new PaddingInfo(6, 6, 0, 0)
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
