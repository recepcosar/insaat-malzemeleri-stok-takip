using DevExpress.XtraReports.UI;
using YapiStok.Business.Modeller;
using YapiStok.Core.Yardimcilar;
using YapiStok.UI.Ortak;
using YapiStok.UI.Raporlar;

namespace YapiStok.UI.Sayfalar;

public class SatislarSayfasi : TemelListeSayfasi<SatisOzeti>
{
    private const string Iptal = "İptal edildi";
    private readonly TarihAraligi _tarih;

    public SatislarSayfasi(Uygulama uygulama) : base(uygulama, "Satışlar")
    {
        _tarih = new TarihAraligi(Yenile);
        KontrolEkle(_tarih);
        SatirDugmesiEkle("Fişi göster", "print/print", s => FisGoster(uygulama, s.Id));
        if (uygulama.Oturum.Kullanici.Yonetebilir) SatirDugmesiEkle("Satışı iptal et", "icon%20builder/actions_undo", IptalEt);
        ExcelDugmesiEkle();

        Gorunum.KolonEkle(nameof(SatisOzeti.FisNo), "Fiş no", 130);
        Gorunum.KolonEkle(nameof(SatisOzeti.Tarih), "Tarih", 130, Ekran.TarihBicimi);
        Gorunum.KolonEkle(nameof(SatisOzeti.Musteri), "Müşteri", 190);
        Gorunum.KolonEkle(nameof(SatisOzeti.Odeme), "Ödeme", 80);
        Gorunum.KolonEkle(nameof(SatisOzeti.Tutar), "Tutar", 110, Ekran.ParaBicimi);
        if (uygulama.Oturum.Kullanici.MaliyetGorebilir) Gorunum.KolonEkle(nameof(SatisOzeti.Kar), "Kâr", 110, Ekran.ParaBicimi);
        Gorunum.KolonEkle(nameof(SatisOzeti.Durum), "Durum", 100);
        Gorunum.KolonEkle(nameof(SatisOzeti.IptalNedeni), "İptal nedeni", 150);
        Gorunum.KolonEkle(nameof(SatisOzeti.Kullanici), "Satan", 80);
        Gorunum.RowStyle += (_, e) =>
        {
            if (Gorunum.GetRow(e.RowHandle) is not SatisOzeti { Durum: Iptal }) return;
            e.Appearance.ForeColor = Color.Gray;
            e.Appearance.FontStyleDelta = FontStyle.Strikeout;
        };
    }

    protected override List<SatisOzeti> VeriGetir() => Uygulama.Satislar.Listele(_tarih.Baslangic, _tarih.Bitis);
    protected override string AramaMetni(SatisOzeti s) => s.AramaMetni;
    protected override void CiftTiklandi() => FisGoster(Uygulama, Secili!.Id);

    protected override string AltBilgi(List<SatisOzeti> g)
    {
        var gecerli = g.Where(s => s.Durum != Iptal).ToList();
        string metin = $"{gecerli.Count} satış  ·  toplam {gecerli.Sum(s => s.Tutar).ToString(Ekran.ParaBicimi)} (iptaller hariç)";
        return Uygulama.Oturum.Kullanici.MaliyetGorebilir ? $"{metin}  ·  kâr {gecerli.Sum(s => s.Kar ?? 0).ToString(Ekran.ParaBicimi)}" : metin;
    }

    private void IptalEt(SatisOzeti s)
    {
        string? neden = Ekran.MetinSor("Satışı iptal et", $"{s.FisNo} ({s.Tutar.ToString(Ekran.ParaBicimi)}) neden iptal ediliyor?");
        if (neden is not null && Ekran.Dene(() => Uygulama.Satislar.IptalEt(s.Id, neden))) Yenile();
    }

    public static void FisGoster(Uygulama uygulama, int satisId)
        => Ekran.Dene(() => new SatisFisiRaporu(uygulama.Satislar.Getir(satisId)).ShowRibbonPreviewDialog());
}

public class StokHareketleriSayfasi : TemelListeSayfasi<StokHareketiOzeti>
{
    private readonly TarihAraligi _tarih;

    public StokHareketleriSayfasi(Uygulama uygulama) : base(uygulama, "Stok hareketleri")
    {
        _tarih = new TarihAraligi(Yenile);
        KontrolEkle(_tarih);
        ExcelDugmesiEkle();
        Gorunum.KolonEkle(nameof(StokHareketiOzeti.Tarih), "Tarih", 130, Ekran.TarihBicimi);
        Gorunum.KolonEkle(nameof(StokHareketiOzeti.Urun), "Ürün", 230);
        Gorunum.KolonEkle(nameof(StokHareketiOzeti.Tur), "Hareket", 110);
        Gorunum.KolonEkle(nameof(StokHareketiOzeti.Miktar), "Miktar", 90, "+#,##0.##;-#,##0.##");
        Gorunum.KolonEkle(nameof(StokHareketiOzeti.Birim), "Birim", 60);
        Gorunum.KolonEkle(nameof(StokHareketiOzeti.Aciklama), "Açıklama", 220);
        Gorunum.KolonEkle(nameof(StokHareketiOzeti.Kullanici), "Kaydeden", 90);
        Gorunum.OptionsView.ShowGroupPanel = true; // sütunu yukarı sürükleyerek gruplama
    }

    protected override List<StokHareketiOzeti> VeriGetir() => Uygulama.Stok.Hareketler(_tarih.Baslangic, _tarih.Bitis);
    protected override string AramaMetni(StokHareketiOzeti h) => TurkceMetin.Sadelestir($"{h.Urun} {h.Tur} {h.Aciklama}");
}
