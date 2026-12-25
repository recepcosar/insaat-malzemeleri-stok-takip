using DevExpress.XtraEditors;
using YapiStok.Business.Modeller;
using YapiStok.Core.Varliklar;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Formlar;

/// <summary>Seçilen kategorinin fiyatlarını yüzde olarak artırır. Kaydetmeden önce sonucu gösterir.</summary>
public class TopluZamFormu : TemelKartFormu
{
    private const string Hepsi = "Bütün ürünler";

    private readonly Uygulama _uygulama;
    private readonly List<Kategori> _kategoriler;
    private readonly List<UrunOzeti> _urunler;
    private readonly ComboBoxEdit _kategori;
    private readonly SpinEdit _yuzde = SayiKutusu();
    private readonly LabelControl _etkilenen = Ekran.Etiket("");
    private readonly LabelControl _ornek = Ekran.Etiket("");

    public TopluZamFormu(Uygulama uygulama) : base("Toplu zam", "Zammı uygula", genislik: 520)
    {
        _uygulama = uygulama;
        _kategoriler = uygulama.Urunler.Kategoriler();
        _urunler = uygulama.Urunler.Listele();
        _kategori = SecimKutusu(_kategoriler.Select(k => k.Ad).Append(Hepsi));

        SatirEkle("Kategori", _kategori);
        SatirEkle("Zam oranı (%)", _yuzde);
        SatirEkle("Etkilenecek", _etkilenen);
        SatirEkle("Örnek", _ornek);

        _kategori.SelectedIndexChanged += (_, _) => OnizlemeyiYaz();
        _yuzde.EditValueChanged += (_, _) => OnizlemeyiYaz();
        OnizlemeyiYaz();
    }

    private void OnizlemeyiYaz()
    {
        var secilenler = _urunler.Where(u => _kategori.Text == Hepsi || u.Kategori == _kategori.Text).ToList();
        _etkilenen.Text = $"{secilenler.Count} ürün";
        _ornek.Text = secilenler.FirstOrDefault() is { } u
            ? $"{u.Ad}: {u.SatisFiyati.ToString(Ekran.ParaBicimi)} → {Urun.ZamliFiyat(u.SatisFiyati, _yuzde.Value).ToString(Ekran.ParaBicimi)}"
            : "–";
    }

    protected override void KaydetIslemi()
    {
        int? kategoriId = _kategori.Text == Hepsi ? null : _kategoriler[_kategori.SelectedIndex].Id;
        _uygulama.Urunler.TopluZam(kategoriId, _yuzde.Value);
    }
}
