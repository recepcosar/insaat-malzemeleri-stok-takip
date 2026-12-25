using DevExpress.XtraReports.UI;
using YapiStok.Business.Modeller;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Raporlar;

/// <summary>Kategoriye göre gruplanmış stok durumu raporu.</summary>
public class StokRaporu : TemelRapor
{
    public StokRaporu(List<UrunOzeti> urunler) : base("STOK DURUMU")
    {
        Yazi(Ust, $"{DateTime.Now:dd.MM.yyyy HH:mm}  ·  {urunler.Count} ürün  ·  {urunler.Count(u => u.Kritik)} kritik", 0, 110, Genislik);
        Ust.HeightF = 190;

        var grup = new GroupHeaderBand { HeightF = 80 + SatirYuksekligi, RepeatEveryPage = true };
        grup.GroupFields.Add(new GroupField(nameof(UrunOzeti.Kategori)));
        Yazi(grup, "", 0, 10, Genislik, 65, 11, kalin: true)
            .ExpressionBindings.Add(new ExpressionBinding("Text", $"[{nameof(UrunOzeti.Kategori)}]"));
        Bands.Add(grup);

        Sutun(grup, 80, "Ürün", nameof(UrunOzeti.Ad), 0, 620);
        Sutun(grup, 80, "Stok", nameof(UrunOzeti.StokAciklamasi), 620, 640);
        Sutun(grup, 80, "Satış fiyatı", nameof(UrunOzeti.SatisFiyati), 1260, 270, Ekran.ParaBicimi);
        Sutun(grup, 80, "Durum", nameof(UrunOzeti.Durum), 1560, 340);
        DataSource = urunler;
    }
}
