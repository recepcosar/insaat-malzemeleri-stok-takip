using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using YapiStok.Business.Modeller;
using YapiStok.Core.Varliklar;
using YapiStok.UI.Ortak;
using YapiStok.UI.Sayfalar;

namespace YapiStok.UI;

/// <summary>Ana pencere: solda menü, sağda seçilen sayfa. Menüde yalnızca kullanıcının yetkili olduğu sayfalar görünür.</summary>
public class AnaForm : XtraForm
{
    private record MenuOgesi(string Ad, string Simge, Func<Kullanici, bool> Yetki, Func<TemelSayfa> SayfaOlustur);

    private readonly Uygulama _uygulama;
    private readonly PanelControl _sayfaAlani = new() { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
    private readonly LabelControl _baslik = Ekran.Etiket("", 18, kalin: true);
    private readonly AccordionControl _menu = new() { Dock = DockStyle.Left };

    public bool OturumKapatildi { get; private set; }

    public AnaForm(Uygulama uygulama)
    {
        _uygulama = uygulama;
        var kullanici = uygulama.Oturum.Kullanici;
        AutoScaleMode = AutoScaleMode.None;
        Text = $"{Ekran.ProgramAdi} – {kullanici.AdSoyad} ({kullanici.Rol.Metin()})";
        ClientSize = new Size(Ekran.Px(1280), Ekran.Px(760));
        WindowState = FormWindowState.Maximized;
        StartPosition = FormStartPosition.CenterScreen;

        _baslik.Dock = DockStyle.Fill;
        var ust = new PanelControl { Dock = DockStyle.Top, Height = Ekran.Px(48), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        ust.Controls.Add(_baslik);
        ust.Controls.Add(TemaKutusu());
        var sag = new PanelControl
        {
            Dock = DockStyle.Fill, Padding = new Padding(Ekran.Px(20), Ekran.Px(14), Ekran.Px(20), Ekran.Px(12)),
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
        };
        sag.Controls.Add(_sayfaAlani);
        sag.Controls.Add(ust);

        MenuyuKur(kullanici);
        Controls.Add(sag);
        Controls.Add(_menu);
    }

    /// <summary>Sağ üstteki tema seçimi. Seçilen tema hemen uygulanır ve ayar dosyasına yazılır.</summary>
    private static ComboBoxEdit TemaKutusu()
    {
        var ayarlar = Ayarlar.Oku();
        var kutu = new ComboBoxEdit { Dock = DockStyle.Right, Width = Ekran.Px(150), ToolTip = "Programın görünümü" };
        kutu.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        kutu.Properties.Items.AddRange(Temalar.Adlar.ToArray());
        kutu.CustomDisplayText += (_, e) => e.DisplayText = $"Tema: {e.Value}";
        kutu.EditValue = ayarlar.Tema;
        kutu.SelectedIndexChanged += (_, _) => Ekran.Dene(() =>
        {
            ayarlar.Tema = (string)kutu.EditValue;
            Temalar.Uygula(ayarlar.Tema);
            ayarlar.Kaydet();
        });
        return kutu;
    }

    private List<MenuOgesi> MenuOgeleri() =>
    [
        new("Ana ekran", "icon%20builder/actions_home", k => k.SatisYapabilir, () => new AnaEkranSayfasi(_uygulama)),
        new("Hızlı satış", "icon%20builder/shopping_shoppingcart", k => k.SatisYapabilir, () => new HizliSatisSayfasi(_uygulama)),
        new("Satışlar", "outlook%20inspired/sales", k => k.SatisYapabilir, () => new SatislarSayfasi(_uygulama)),
        new("Ürünler ve stok", "outlook%20inspired/products", _ => true, () => new UrunlerSayfasi(_uygulama)),
        new("Stok hareketleri", "icon%20builder/shopping_box", k => k.StokIsleyebilir, () => new StokHareketleriSayfasi(_uygulama)),
        new("Müşteriler", "outlook%20inspired/customers", k => k.SatisYapabilir, () => new MusterilerSayfasi(_uygulama)),
        new("Sipariş önerisi (yapay zekâ)", "chart/chart", k => k.StokIsleyebilir, () => new TahminSayfasi(_uygulama)),
        new("Kategoriler", "business%20objects/bo_category", k => k.Yonetebilir, () => new KategorilerSayfasi(_uygulama)),
        new("Kullanıcılar", "icon%20builder/actions_user", k => k.Yonetebilir, () => new KullanicilarSayfasi(_uygulama))
    ];

    private void MenuyuKur(Kullanici kullanici)
    {
        _menu.Width = Ekran.Px(270);
        _menu.AllowItemSelection = true;
        var ogeler = MenuOgeleri().Where(o => o.Yetki(kullanici)).ToList();
        foreach (var oge in ogeler)
        {
            var satir = MenuSatiri(oge.Ad, oge.Simge);
            satir.Click += (_, _) => SayfaAc(oge.SayfaOlustur);
            _menu.Elements.Add(satir);
        }

        var cikis = MenuSatiri("Çıkış yap", "outlook%20inspired/close");
        cikis.Click += (_, _) => { OturumKapatildi = true; Close(); };
        _menu.Elements.Add(cikis);

        Load += (_, _) =>
        {
            _menu.SelectedElement = _menu.Elements[0];
            SayfaAc(ogeler[0].SayfaOlustur);
        };
    }

    private static AccordionControlElement MenuSatiri(string ad, string simge)
    {
        var satir = new AccordionControlElement(ElementStyle.Item) { Text = ad, Height = Ekran.Px(46) };
        satir.ImageOptions.SvgImage = Ekran.Simge(simge);
        satir.ImageOptions.SvgImageSize = new Size(Ekran.Px(22), Ekran.Px(22));
        return satir;
    }

    /// <summary>Hangi sayfa olduğunu bilmesi gerekmez: hepsi TemelSayfa'dır (çok biçimlilik).</summary>
    private void SayfaAc(Func<TemelSayfa> sayfaOlustur) => Ekran.Dene(() =>
    {
        TemelSayfa yeni = sayfaOlustur();
        foreach (Control eski in _sayfaAlani.Controls.Cast<Control>().ToList()) eski.Dispose();
        _baslik.Text = yeni.Baslik;
        _sayfaAlani.Controls.Add(yeni);
        yeni.Yenile();
    });
}
