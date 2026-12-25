using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using YapiStok.Business.YapayZeka;
using YapiStok.Core.Yardimcilar;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Sayfalar;

/// <summary>Yapay zekâ ekranı: üstte sipariş önerileri, altta seçili ürünün geçmişi ve 30 günlük tahmini.</summary>
public class TahminSayfasi : TemelListeSayfasi<SiparisOnerisi>
{
    private const int GosterilenGecmis = 90;
    private readonly ChartControl _grafik = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _karne = Ekran.Etiket("");
    private int? _cizilenUrun;

    public TahminSayfasi(Uygulama uygulama) : base(uygulama, "Sipariş önerisi (yapay zekâ)")
    {
        ExcelDugmesiEkle();
        Gorunum.KolonEkle(nameof(SiparisOnerisi.Urun), "Ürün", 220);
        Gorunum.KolonEkle(nameof(SiparisOnerisi.Stok), "Eldeki", 90, Ekran.MiktarBicimi);
        Gorunum.KolonEkle(nameof(SiparisOnerisi.BeklenenSatis), "30 günde beklenen satış", 150, Ekran.MiktarBicimi);
        Gorunum.KolonEkle(nameof(SiparisOnerisi.KacGunYeter), "Stok kaç gün yeter", 120);
        Gorunum.KolonEkle(nameof(SiparisOnerisi.OnerilenSiparis), "Önerilen sipariş", 120, Ekran.MiktarBicimi);
        Gorunum.KolonEkle(nameof(SiparisOnerisi.Birim), "Birim", 60);
        Gorunum.KolonEkle(nameof(SiparisOnerisi.Yontem), "Seçilen yöntem", 110);
        Gorunum.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(SiparisOnerisi.KacGunYeter) && e.Value is null) e.DisplayText = "30+";
        };

        _karne.Dock = DockStyle.Bottom;
        _karne.Padding = new Padding(Ekran.Px(4), Ekran.Px(6), 0, 0);
        var alt = new PanelControl { Dock = DockStyle.Bottom, Height = Ekran.Px(340), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        alt.Controls.Add(_grafik);
        alt.Controls.Add(_karne);
        Controls.Add(alt);
        alt.SendToBack(); // önce alt panel yerleşir, kalan yeri liste doldurur
    }

    protected override List<SiparisOnerisi> VeriGetir() => Uygulama.Tahmin.Oneriler();
    protected override string AramaMetni(SiparisOnerisi s) => TurkceMetin.Sadelestir(s.Urun);
    protected override string AltBilgi(List<SiparisOnerisi> g)
        => $"{g.Count(s => s.OnerilenSiparis > 0)} ürün için sipariş öneriliyor  ·  öneri = beklenen satış + kritik stok − eldeki";

    protected override void SecimDegisti()
    {
        if (Secili is null || Secili.UrunId == _cizilenUrun) return;
        _cizilenUrun = Secili.UrunId;
        Ekran.Dene(() => Ciz(Uygulama.Tahmin.Hesapla(Secili.UrunId)));
    }

    private void Ciz(UrunTahmini t)
    {
        var gecmis = new Series("Gerçek satış", ViewType.Line);
        foreach (var g in t.Gecmis.TakeLast(GosterilenGecmis)) gecmis.Points.Add(new SeriesPoint(g.Gun, (double)g.Miktar));
        var tahmin = new Series("Tahmin", ViewType.Line);
        foreach (var g in t.Gelecek) tahmin.Points.Add(new SeriesPoint(g.Gun, (double)g.Miktar));
        var aralik = new Series("Olası aralık (%90)", ViewType.RangeArea);
        foreach (var g in t.Gelecek) aralik.Points.Add(new SeriesPoint(g.Gun, (double)g.Alt, (double)g.Ust));

        _grafik.Series.Clear();
        _grafik.Series.AddRange([aralik, gecmis, tahmin]);
        aralik.View.Color = Color.Orange;
        ((RangeAreaSeriesView)aralik.View).Transparency = 200;
        gecmis.View.Color = Color.SteelBlue;
        tahmin.View.Color = Color.OrangeRed;
        ((LineSeriesView)tahmin.View).LineStyle.Thickness = 3;
        _grafik.Titles.Clear();
        _grafik.Titles.Add(new ChartTitle
        {
            Text = $"{t.Oneri.Urun} – günlük satış ({t.Oneri.Birim})", DXFont = new DevExpress.Drawing.DXFont("Segoe UI", 12)
        });
        if (_grafik.Diagram is XYDiagram d) d.AxisX.Label.TextPattern = "{A:dd.MM}";

        _karne.Text = t.GeriTestler.Count == 0
            ? "Geri test için yeterli satış geçmişi yok; basit ortalama kullanıldı."
            : "Geri test (son 30 gün modelden saklandı):  " + string.Join("   |   ", t.GeriTestler.Select(g =>
                $"{g.Motor}: tahmin {g.Tahmin:#,##0}, gerçek {g.Gerceklesen:#,##0}, sapma %{g.SapmaYuzdesi:0.#}"));
    }
}
