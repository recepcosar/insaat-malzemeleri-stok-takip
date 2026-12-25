using DevExpress.LookAndFeel;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using YapiStok.Business.Modeller;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Sayfalar;

public class AnaEkranSayfasi : TemelSayfa
{
    private readonly TableLayoutPanel _kartlar = new() { Dock = DockStyle.Top, Height = Ekran.Px(104), RowCount = 1 };
    private readonly LabelControl _uyari = Ekran.Etiket("");
    private readonly SimpleButton _ornekVeri;
    private readonly ChartControl _grafik = new() { Dock = DockStyle.Fill };
    private readonly ChartControl _pasta = new() { Dock = DockStyle.Fill };
    private readonly GridControl _kritikler;
    private readonly GridControl _enCokSatanlar;

    /// <summary>Hem açık hem koyu zeminde birbirinden ayrılan, renk körlüğüne uygun 6 renk.</summary>
    private static readonly string[] PastaRenkleri = ["#338CED", "#E76624", "#00A888", "#D28E05", "#E24D8B", "#0AAC23"];

    public AnaEkranSayfasi(Uygulama uygulama) : base(uygulama, "Ana ekran")
    {
        _uyari.Dock = DockStyle.Top;
        _uyari.Appearance.ForeColor = DXSkinColors.ForeColors.Warning;
        _uyari.Padding = new Padding(0, 0, 0, Ekran.Px(8));

        _ornekVeri = Ekran.Dugme("Örnek veri yükle (sunum için uydurma 1 yıllık veri)", "chart/chart", OrnekVeriYukle);
        _ornekVeri.Dock = DockStyle.Top;
        _ornekVeri.Visible = false;

        var (kritikler, g1) = Izgara.Olustur();
        _kritikler = kritikler;
        g1.KolonEkle(nameof(UrunOzeti.Ad), "Kritik stoktaki ürün", 200);
        g1.KolonEkle(nameof(UrunOzeti.Stok), "Kalan", 70, Ekran.MiktarBicimi);
        g1.KolonEkle(nameof(UrunOzeti.Birim), "Birim", 60);

        var (enCok, g2) = Izgara.Olustur();
        _enCokSatanlar = enCok;
        g2.KolonEkle(nameof(EnCokSatan.Urun), "Son 30 günde en çok satanlar", 200);
        g2.KolonEkle(nameof(EnCokSatan.Tutar), "Tutar", 110, Ekran.ParaBicimi);

        _pasta.PaletteRepository.Add("Pasta", new Palette("Pasta", PastaRenkleri.Select(r => new PaletteEntry(ColorTranslator.FromHtml(r))).ToArray()));
        _pasta.PaletteName = "Pasta";

        var alt = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        alt.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        alt.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        alt.Controls.Add(_grafik, 0, 0);
        alt.Controls.Add(_pasta, 0, 1);
        alt.Controls.Add(_kritikler, 1, 0);
        alt.Controls.Add(_enCokSatanlar, 1, 1);

        Controls.Add(alt);
        Controls.Add(_kartlar);
        Controls.Add(_ornekVeri);
        Controls.Add(_uyari);
    }

    public override void Yenile() => Ekran.Dene(() =>
    {
        AnaEkranOzeti ozet = Uygulama.Ozet.Hazirla();

        KartlariCiz(ozet);
        GrafigiCiz(ozet.Son30Gun);
        PastayiCiz(ozet.KategoriSatislari);
        _kritikler.DataSource = ozet.KritikUrunler;
        _enCokSatanlar.DataSource = ozet.EnCokSatanlar;
        _uyari.Text = ozet.OrnekVeriVar ? "Bu ekrandaki veriler sunum için üretilmiş ÖRNEK veridir; gerçek bir işletmeye ait değildir." : "";
        _uyari.Visible = ozet.OrnekVeriVar;
        _ornekVeri.Visible = Uygulama.Oturum.Kullanici.Yonetebilir && Uygulama.OrnekVeri.Yuklenebilir();
    });

    private void KartlariCiz(AnaEkranOzeti ozet)
    {
        List<(string Baslik, string Deger)> kartlar =
        [
            ($"Bugünkü satış ({ozet.BugunkuFis} fiş)", ozet.BugunkuSatis.ToString(Ekran.ParaBicimi)),
            ("Bugün kasaya giren", ozet.BugunkuTahsilat.ToString(Ekran.ParaBicimi)),
            ("Müşterilerden alacak", ozet.ToplamAlacak.ToString(Ekran.ParaBicimi))
        ];
        if (ozet.StokDegeri is decimal deger) kartlar.Add(("Stok değeri (maliyet)", deger.ToString(Ekran.ParaBicimi)));

        _kartlar.Controls.Clear();
        _kartlar.ColumnStyles.Clear();
        _kartlar.ColumnCount = kartlar.Count;
        foreach (var (baslik, metin) in kartlar)
        {
            var kart = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, Ekran.Px(12), Ekran.Px(12)), Padding = new Padding(Ekran.Px(14), Ekran.Px(10), 0, 0) };
            var ust = Ekran.Etiket(baslik);
            var alt = Ekran.Etiket(metin, 17, kalin: true);
            ust.Dock = alt.Dock = DockStyle.Top;
            alt.Padding = new Padding(0, Ekran.Px(4), 0, 0);
            kart.Controls.Add(alt);
            kart.Controls.Add(ust);
            _kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / kartlar.Count));
            _kartlar.Controls.Add(kart);
        }
    }

    private void GrafigiCiz(IReadOnlyList<GunlukTutar> gunler)
    {
        BaslikYaz(_grafik, "Son 30 gün satış (₺)");
        var seri = new Series("Satış", ViewType.Bar);
        foreach (var gun in gunler) seri.Points.Add(new SeriesPoint(gun.Gun, (double)gun.Tutar));
        _grafik.Series.Add(seri);
        _grafik.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
        if (_grafik.Diagram is XYDiagram d)
        {
            d.AxisX.Label.TextPattern = "{A:dd.MM}";
            d.AxisY.Label.TextPattern = "{V:#,##0}";
        }
    }

    /// <summary>Satışın kategorilere dağılımı. Dilimler okunabilsin diye ilk 5 kategori ayrı, kalanlar "Diğer".</summary>
    private void PastayiCiz(IReadOnlyList<KategoriSatisi> kategoriler)
    {
        BaslikYaz(_pasta, "Kategorilere göre satış (son 30 gün)");
        var seri = new Series("Kategori", ViewType.Pie);
        foreach (var k in kategoriler) seri.Points.Add(new SeriesPoint(k.Kategori, (double)k.Tutar));

        seri.TopNOptions.Enabled = true;
        seri.TopNOptions.Mode = TopNMode.Count;
        seri.TopNOptions.Count = 5;
        seri.TopNOptions.OthersArgument = "Diğer";
        seri.Label.TextPattern = "{A} {VP:P0}";
        ((PieSeriesLabel)seri.Label).Position = PieSeriesLabelPosition.TwoColumns;
        seri.ToolTipPointPattern = "{A}: {V:#,##0.00} ₺";
        _pasta.ToolTipEnabled = DevExpress.Utils.DefaultBoolean.True;
        _pasta.Series.Add(seri);
        _pasta.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False; // ad ve yüzde dilimin yanında yazıyor
    }

    private static void BaslikYaz(ChartControl grafik, string baslik)
    {
        grafik.Series.Clear();
        grafik.Titles.Clear();
        grafik.Titles.Add(new ChartTitle { Text = baslik, DXFont = new DevExpress.Drawing.DXFont("Segoe UI", 12) });
    }

    private void OrnekVeriYukle()
    {
        if (!Ekran.Onayla("12 ürün, 5 müşteri ve 1 yıllık UYDURMA satış eklenecek. Kendi eklediğin ürünler değişmez. Devam edilsin mi?")) return;
        if (Ekran.Dene(() => Uygulama.OrnekVeri.Yukle())) Yenile();
    }
}
