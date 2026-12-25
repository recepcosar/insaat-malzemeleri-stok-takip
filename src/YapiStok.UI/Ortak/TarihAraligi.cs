using DevExpress.XtraEditors;

namespace YapiStok.UI.Ortak;

/// <summary>"Başlangıç – bitiş" tarih kutuları.</summary>
public class TarihAraligi : FlowLayoutPanel
{
    private readonly DateEdit _bas = Kutu(DateTime.Today.AddDays(-30));
    private readonly DateEdit _bit = Kutu(DateTime.Today);

    public TarihAraligi(Action degisince)
    {
        Size = new Size(Ekran.Px(296), Ekran.Px(44)); // iki kutu yan yana
        WrapContents = false;
        Margin = new Padding(0);
        Controls.AddRange([_bas, _bit]);
        _bas.EditValueChanged += (_, _) => degisince();
        _bit.EditValueChanged += (_, _) => degisince();
    }

    public DateTime Baslangic => _bas.DateTime.Date;
    public DateTime Bitis => _bit.DateTime.Date;

    private static DateEdit Kutu(DateTime deger)
    {
        var kutu = new DateEdit { Width = Ekran.Px(140), DateTime = deger, Margin = new Padding(0, Ekran.Px(4), Ekran.Px(8), 0) };
        kutu.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.False;
        return kutu;
    }
}
