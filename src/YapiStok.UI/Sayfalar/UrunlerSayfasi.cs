using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using YapiStok.Business.Modeller;
using YapiStok.UI.Formlar;
using YapiStok.UI.Ortak;
using YapiStok.UI.Raporlar;

namespace YapiStok.UI.Sayfalar;

public class UrunlerSayfasi : TemelListeSayfasi<UrunOzeti>
{
    private readonly CheckEdit _pasifler;

    public UrunlerSayfasi(Uygulama uygulama) : base(uygulama, "Ürünler ve stok")
    {
        var kullanici = uygulama.Oturum.Kullanici;
        if (kullanici.Yonetebilir)
        {
            DugmeEkle("Yeni", "icon%20builder/actions_add", YeniUrun);
            SatirDugmesiEkle("Düzenle", "dashboards/edit", u => FormAc(new UrunFormu(uygulama, u.Id)));
        }
        if (kullanici.StokIsleyebilir)
        {
            SatirDugmesiEkle("Mal girişi", "icon%20builder/shopping_box", u => FormAc(new MalGirisiFormu(uygulama, u.Id)));
            SatirDugmesiEkle("Fire", "outlook%20inspired/cancel", u => FormAc(new FireFormu(uygulama, u.Id)));
            SatirDugmesiEkle("Sayım", "content/barcode", u => FormAc(new SayimFormu(uygulama, u.Id)));
        }
        SatirDugmesiEkle("Stok kartı", "outlook%20inspired/customerprofilereport", u => FormAc(new StokKartiFormu(uygulama, u)));
        if (kullanici.Yonetebilir) SatirDugmesiEkle("Sil / geri getir", "icon%20builder/actions_trash", SilGeriGetir);
        if (kullanici.Yonetebilir) DugmeEkle("Toplu zam", "business%20objects/bo_price_item", () => FormAc(new TopluZamFormu(uygulama)));
        ExcelDugmesiEkle();
        DugmeEkle("Rapor", "print/print", () => Ekran.Dene(() => new StokRaporu(uygulama.Urunler.Listele()).Goster()));
        _pasifler = PasifKutusuEkle();

        Gorunum.KolonEkle(nameof(UrunOzeti.Ad), "Ürün", 230);
        Gorunum.KolonEkle(nameof(UrunOzeti.Kategori), "Kategori", 120);
        Gorunum.KolonEkle(nameof(UrunOzeti.StokAciklamasi), "Stok", 270);
        Gorunum.KolonEkle(nameof(UrunOzeti.KritikStok), "Kritik stok", 90, Ekran.MiktarBicimi);
        Gorunum.KolonEkle(nameof(UrunOzeti.SatisFiyati), "Satış fiyatı", 110, Ekran.ParaBicimi);
        if (kullanici.MaliyetGorebilir)
        {
            Gorunum.KolonEkle(nameof(UrunOzeti.Maliyet), "Maliyet", 100, Ekran.ParaBicimi);
            Gorunum.KolonEkle(nameof(UrunOzeti.StokDegeri), "Stok değeri", 130, Ekran.ParaBicimi);
        }
        Gorunum.KolonEkle(nameof(UrunOzeti.Durum), "Durum", 80);
        Gorunum.RowStyle += (_, e) =>
        {
            if (Gorunum.GetRow(e.RowHandle) is not UrunOzeti u) return;
            if (!u.Aktif) e.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
            else if (u.Kritik) e.Appearance.ForeColor = DXSkinColors.ForeColors.Critical;
        };
    }

    protected override List<UrunOzeti> VeriGetir() => Uygulama.Urunler.Listele(_pasifler.Checked);
    protected override string AramaMetni(UrunOzeti u) => u.AramaMetni;

    protected override string AltBilgi(List<UrunOzeti> g)
    {
        string metin = $"{g.Count} ürün  ·  {g.Count(u => u is { Aktif: true, Kritik: true })} kritik";
        return Uygulama.Oturum.Kullanici.MaliyetGorebilir
            ? $"{metin}  ·  stok değeri {g.Sum(u => u.StokDegeri ?? 0).ToString(Ekran.ParaBicimi)}" : metin;
    }

    protected override void CiftTiklandi()
    {
        if (Uygulama.Oturum.Kullanici.Yonetebilir) FormAc(new UrunFormu(Uygulama, Secili!.Id));
    }

    /// <summary>Yeni ürünün stoğu 0'dır; satılabilmesi için hemen mal girişi yapmayı önerir.</summary>
    private void YeniUrun()
    {
        using var form = new UrunFormu(Uygulama);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        Yenile();
        if (Ekran.Onayla("Ürün kaydedildi ama stoğu henüz 0.\nŞimdi mal girişi yapmak ister misin?"))
            FormAc(new MalGirisiFormu(Uygulama, form.UrunId));
    }

    private void SilGeriGetir(UrunOzeti u)
    {
        if (u.Aktif && !Ekran.Onayla($"{u.Ad} listeden kaldırılsın mı?\nGeçmiş satışları silinmez, istersen geri getirebilirsin.")) return;
        if (Ekran.Dene(() => Uygulama.Urunler.AktifligiDegistir(u.Id))) Yenile();
    }
}
