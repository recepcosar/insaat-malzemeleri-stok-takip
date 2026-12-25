using DevExpress.XtraReports.UI;
using YapiStok.Business.Modeller;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Raporlar;

/// <summary>Kategoriye göre gruplanmış stok durumu raporu.</summary>
public class StokRaporu : TemelRapor
{
    public StokRaporu(List<UrunOzeti> urunler) : base("STOK DURUMU")
    {
        Yazi(Ust, $"{DateTime.Now:dd.MM.yyyy HH:mm}  ·  {urunler.Count} ürün  ·  {urunler.Count(u => u.Kritik)} kritik", 0, 45, Genislik);
        Ust.HeightF = 76;

        var grup = new GroupHeaderBand { HeightF = 32 + SatirYuksekligi, RepeatEveryPage = true };
        grup.GroupFields.Add(new GroupField(nameof(UrunOzeti.Kategori)));
        Yazi(grup, "", 0, 4, Genislik, 26, 11, kalin: true)
            .ExpressionBindings.Add(new ExpressionBinding("Text", $"[{nameof(UrunOzeti.Kategori)}]"));
        Bands.Add(grup);

        Sutun(grup, 32, "Ürün", nameof(UrunOzeti.Ad), 0, 240);
        Sutun(grup, 32, "Stok", nameof(UrunOzeti.StokAciklamasi), 240, 250);
        Sutun(grup, 32, "Satış fiyatı", nameof(UrunOzeti.SatisFiyati), 490, 110, Ekran.ParaBicimi);
        Sutun(grup, 32, "Durum", nameof(UrunOzeti.Durum), 620, 120);
        DataSource = urunler;
    }
}
