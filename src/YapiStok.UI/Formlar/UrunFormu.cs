using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Formlar;

/// <summary>Ürün kartı. Seçilen türe göre (paketli / demir / seramik) farklı alanlar görünür.</summary>
public class UrunFormu : TemelKartFormu
{
    private const string Paketli = "Paketli", Demir = "Demir", Seramik = "Seramik";

    private readonly Uygulama _uygulama;
    private readonly int? _id;
    private List<Kategori> _kategoriler;

    private readonly ComboBoxEdit _tur = SecimKutusu([Paketli, Demir, Seramik]);
    private readonly TextEdit _ad = MetinKutusu();
    private readonly ComboBoxEdit _kategori;
    private readonly SpinEdit _fiyat = SayiKutusu();
    private readonly SpinEdit _kdv = SayiKutusu(20, "n0");
    private readonly SpinEdit _kritik = SayiKutusu();
    private readonly TextEdit _anaBirim = MetinKutusu("torba");
    private readonly TextEdit _paketAdi = MetinKutusu("palet");
    private readonly SpinEdit _paketIci = SayiKutusu(40);
    private readonly CheckEdit _bolunebilir = new() { Text = "Küsuratlı satılabilir (1,5 m³ gibi)" };
    private readonly SpinEdit _cap = SayiKutusu(12, "n0");
    private readonly SpinEdit _boy = SayiKutusu(12);
    private readonly SpinEdit _kutu = SayiKutusu(1.44m);

    /// <summary>Her türün kendine özel satırları.</summary>
    private readonly Dictionary<string, List<LayoutControlItem>> _turSatirlari;

    public UrunFormu(Uygulama uygulama, int? id = null) : base(id is null ? "Yeni ürün" : "Ürünü düzenle", genislik: 520)
    {
        _uygulama = uygulama;
        _id = id;
        _kategoriler = uygulama.Urunler.Kategoriler();
        _kategori = SecimKutusu(_kategoriler.Select(k => k.Ad));
        _kategori.Properties.NullValuePrompt = _kategoriler.Count > 0 ? "Kategori seç" : "Tıkla, kategori ekle";
        _kategori.SelectedIndex = -1; // ilk kategori kendiliğinden seçilmesin, ürün yanlış yere gitmesin
        _kategori.Properties.Buttons.Add(new EditorButton(ButtonPredefines.Plus) { ToolTip = "Yeni kategori ekle" });
        _kategori.ButtonClick += (_, e) => { if (e.Button.Kind == ButtonPredefines.Plus) YeniKategori(); };
        _kategori.QueryPopUp += (_, e) =>
        {
            if (_kategoriler.Count > 0) return;
            e.Cancel = true; // boş liste açmak yerine yeni kategori sor
            BeginInvoke(YeniKategori);
        };

        SatirEkle("Tür", _tur);
        SatirEkle("Ürün adı", _ad);
        SatirEkle("Kategori", _kategori);
        SatirEkle("Satış fiyatı (KDV dahil, ana birim)", _fiyat);
        SatirEkle("KDV oranı (%)", _kdv);
        SatirEkle("Kritik stok (ana birim)", _kritik);
        _turSatirlari = new()
        {
            [Paketli] = [SatirEkle("Ana birim", _anaBirim), SatirEkle("Paket adı", _paketAdi), SatirEkle("Bir pakette kaç tane", _paketIci),
                         SatirEkle("", _bolunebilir)],
            [Demir] = [SatirEkle("Çap (mm)", _cap), SatirEkle("Çubuk boyu (metre)", _boy)],
            [Seramik] = [SatirEkle("Bir kutu kaç m²", _kutu)]
        };

        if (id is int mevcut) Doldur(uygulama.Urunler.Getir(mevcut));
        _tur.SelectedIndexChanged += (_, _) => TurDegisti();
        TurDegisti();
    }

    /// <summary>Yeni ürün kaydedilince aldığı numara.</summary>
    public int UrunId { get; private set; }

    /// <summary>Formdan çıkmadan kategori ekler ve eklenen kategoriyi seçer.</summary>
    private void YeniKategori()
    {
        int yeniId = 0;
        if (Ekran.MetinSor("Yeni kategori", "Kategori adı:") is not string ad) return;
        if (!Ekran.Dene(() => yeniId = _uygulama.Urunler.KategoriEkle(ad))) return;

        _kategoriler = _uygulama.Urunler.Kategoriler();
        SecenekleriDoldur(_kategori, _kategoriler.Select(k => k.Ad));
        _kategori.SelectedIndex = _kategoriler.FindIndex(k => k.Id == yeniId);
    }

    private void TurDegisti()
    {
        foreach (var (tur, satirlar) in _turSatirlari)
            foreach (var satir in satirlar)
                satir.Visibility = tur == _tur.Text ? LayoutVisibility.Always : LayoutVisibility.Never;
        if (IsHandleCreated) BoyutuAyarla();
    }

    private void Doldur(Urun urun)
    {
        _tur.Enabled = _anaBirim.Enabled = false; // değiştirilemez; kural PaketliUrun sınıfında
        _ad.Text = urun.Ad;
        _kategori.SelectedIndex = _kategoriler.FindIndex(k => k.Id == urun.KategoriId);
        _fiyat.Value = urun.SatisFiyati;
        _kdv.Value = urun.KdvOrani;
        _kritik.Value = urun.KritikStok;
        switch (urun)
        {
            case PaketliUrun p:
                _tur.Text = Paketli; _anaBirim.Text = p.AnaBirimAdi; _paketAdi.Text = p.PaketAdi; _paketIci.Value = p.PaketIciMiktar;
                _bolunebilir.Checked = p.Bolunebilir;
                break;
            case DemirUrun d:
                _tur.Text = Demir; _cap.Value = d.CapMm; _boy.Value = d.BoyMetre;
                break;
            case SeramikUrun s:
                _tur.Text = Seramik; _kutu.Value = s.KutuMetrekare;
                break;
        }
    }

    protected override void KaydetIslemi()
    {
        if (_kategori.SelectedIndex < 0) throw new DogrulamaHatasi("Kategori seçmelisin. Listede yoksa kutunun yanındaki + düğmesiyle ekle.");
        int kategoriId = _kategoriler[_kategori.SelectedIndex].Id;

        if (_id is null)
        {
            Urun yeni = _tur.Text switch
            {
                Demir => new DemirUrun(_ad.Text, kategoriId, _fiyat.Value, _kritik.Value, _cap.Value, _boy.Value, _kdv.Value),
                Seramik => new SeramikUrun(_ad.Text, kategoriId, _fiyat.Value, _kritik.Value, _kutu.Value, _kdv.Value),
                _ => new PaketliUrun(_ad.Text, kategoriId, _fiyat.Value, _kritik.Value, _anaBirim.Text, _paketAdi.Text,
                                     _paketIci.Value, _kdv.Value, _bolunebilir.Checked)
            };
            UrunId = _uygulama.Urunler.Ekle(yeni);
            return;
        }

        _uygulama.Urunler.Guncelle(_id.Value, urun =>
        {
            urun.Ad = _ad.Text;
            urun.KategoriId = kategoriId;
            urun.SatisFiyati = _fiyat.Value;
            urun.KdvOrani = _kdv.Value;
            urun.KritikStok = _kritik.Value;
            switch (urun)
            {
                case PaketliUrun p: p.PaketAyarla(_paketAdi.Text, _paketIci.Value, _bolunebilir.Checked); break;
                case DemirUrun d: d.OlcuAyarla(_cap.Value, _boy.Value); break;
                case SeramikUrun s: s.KutuAyarla(_kutu.Value); break;
            }
        });
    }
}
