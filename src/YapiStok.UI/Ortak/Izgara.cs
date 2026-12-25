using DevExpress.Utils;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace YapiStok.UI.Ortak;

/// <summary>GridView için genişletme (extension) metotları: her ızgara aynı görünür.</summary>
public static class Izgara
{
    public static (GridControl Kontrol, GridView Gorunum) Olustur(bool duzenlenebilir = false)
    {
        var kontrol = new GridControl { Dock = DockStyle.Fill };
        var gorunum = new GridView(kontrol);
        kontrol.MainView = gorunum;
        kontrol.ViewCollection.Add(gorunum);

        gorunum.OptionsBehavior.AutoPopulateColumns = false;
        gorunum.OptionsBehavior.Editable = duzenlenebilir;
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.ShowIndicator = false;
        gorunum.OptionsView.EnableAppearanceEvenRow = true;
        gorunum.OptionsSelection.EnableAppearanceFocusedCell = duzenlenebilir;
        gorunum.FocusRectStyle = DrawFocusRectStyle.RowFocus;
        gorunum.RowHeight = 30;
        return (kontrol, gorunum);
    }

    public static GridColumn KolonEkle(this GridView gorunum, string alan, string baslik, int genislik = 100, string? bicim = null)
    {
        var kolon = gorunum.Columns.AddVisible(alan, baslik);
        kolon.Width = genislik;
        kolon.OptionsColumn.AllowEdit = false;
        if (bicim is not null)
        {
            kolon.DisplayFormat.FormatType = bicim.Contains("yyyy") ? FormatType.DateTime : FormatType.Numeric;
            kolon.DisplayFormat.FormatString = bicim;
        }
        return kolon;
    }
}
