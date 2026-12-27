using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using YapiStok.Business.Modeller;
using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;
using YapiStok.Core.Yardimcilar;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Sayfalar;

/// <summary>Sepetteki satır. Tutarı kendisi hesaplamaz, servise sorar.</summary>
public class SepetKalemi(Urun urun, Func<Urun, decimal, string, SatisSatiri> hesapla)
{
    public Urun Urun { get; } = urun;
    public string Ad => Urun.Ad;
    public decimal Miktar { get; set; } = 1;
    public string Birim { get; set; } = urun.AnaBirim;
    public decimal Tutar => hesapla(Urun, Miktar, Birim).Tutar;

    /// <summary>Stoktan ne düşeceği: "20 m²" yazılınca "14 kutu" görünür.</summary>
    public string StoktanDusen => $"{hesapla(Urun, Miktar, Birim).AnaMiktar:#,##0.##} {Urun.AnaBirim}";
}

/// <summary>Kasa ekranı: solda ürün ara, sağda sepet, altta ödeme.</summary>
public class HizliSatisSayfasi : TemelSayfa
{
    private readonly TextEdit _arama = new() { Dock = DockStyle.Top };
    private readonly GridControl _urunKontrol;
    private readonly GridView _urunGorunum;
    private readonly GridControl _sepetKontrol;
    private readonly GridView _sepetGorunum;
    private readonly BindingList<SepetKalemi> _sepet = [];
    private readonly RadioGroup _odeme = new() { Dock = DockStyle.Top, Height = Ekran.Px(48) };
    private readonly SearchLookUpEdit _musteri = new() { Dock = DockStyle.Top };
    private readonly LabelControl _toplam = Ekran.Etiket("", 24, kalin: true);
    private List<UrunOzeti> _urunler = [];

    public HizliSatisSayfasi(Uygulama uygulama) : base(uygulama, "Hızlı satış")
    {
        // ---- Sol: ürün listesi ----
        (_urunKontrol, _urunGorunum) = Izgara.Olustur();
        _urunGorunum.KolonEkle(nameof(UrunOzeti.Ad), "Ürün", 210);
        _urunGorunum.KolonEkle(nameof(UrunOzeti.StokAciklamasi), "Stok", 200);
        _urunGorunum.KolonEkle(nameof(UrunOzeti.SatisFiyati), "Fiyat", 100, Ekran.ParaBicimi);
        _urunGorunum.DoubleClick += (_, _) => SepeteEkle();
        _arama.Properties.NullValuePrompt = "Ürün ara, Enter ile sepete ekle…";
        _arama.EditValueChanged += (_, _) => UrunleriFiltrele();
        _arama.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            SepeteEkle();
            e.SuppressKeyPress = true;
        };

        // ---- Sağ: sepet ----
        (_sepetKontrol, _sepetGorunum) = Izgara.Olustur(duzenlenebilir: true);
        _sepetGorunum.KolonEkle(nameof(SepetKalemi.Ad), "Ürün", 190);
        var miktar = _sepetGorunum.KolonEkle(nameof(SepetKalemi.Miktar), "Miktar", 80, Ekran.MiktarBicimi);
        var birim = _sepetGorunum.KolonEkle(nameof(SepetKalemi.Birim), "Birim", 80);
        _sepetGorunum.KolonEkle(nameof(SepetKalemi.StoktanDusen), "Stoktan düşen", 100);
        _sepetGorunum.KolonEkle(nameof(SepetKalemi.Tutar), "Tutar", 110, Ekran.ParaBicimi);
        miktar.OptionsColumn.AllowEdit = birim.OptionsColumn.AllowEdit = true;
        var birimKutusu = new RepositoryItemComboBox { TextEditStyle = TextEditStyles.DisableTextEditor };
        var miktarKutusu = new RepositoryItemSpinEdit { MinValue = 0, MaxValue = 10_000_000 };
        birimKutusu.EditValueChanged += (_, _) => _sepetGorunum.PostEditor();
        _sepetKontrol.RepositoryItems.AddRange([birimKutusu, miktarKutusu]);
        birim.ColumnEdit = birimKutusu;
        miktar.ColumnEdit = miktarKutusu;
        _sepetGorunum.ShownEditor += (_, _) => BirimleriDoldur();
        _sepetGorunum.ValidatingEditor += HucreyiDogrula;
        _sepetGorunum.CellValueChanged += (_, _) => ToplamiYaz();
        _sepetKontrol.DataSource = _sepet;
        _sepet.ListChanged += (_, _) => ToplamiYaz();

        // ---- Sağ alt: ödeme ----
        foreach (var tur in Enum.GetValues<OdemeTuru>()) _odeme.Properties.Items.Add(new RadioGroupItem(tur, tur.Metin()));
        _odeme.Properties.Columns = 3;
        _odeme.SelectedIndex = 0;
        _musteri.Properties.DisplayMember = nameof(MusteriOzeti.Ad);
        _musteri.Properties.ValueMember = nameof(MusteriOzeti.Id);
        _musteri.Properties.NullText = "Müşteri seç (veresiyede zorunlu)";
        var musteriListesi = _musteri.Properties.PopupView as GridView;
        musteriListesi!.KolonEkle(nameof(MusteriOzeti.Ad), "Müşteri", 200);
        musteriListesi!.KolonEkle(nameof(MusteriOzeti.Bakiye), "Borcu", 110, Ekran.ParaBicimi);
        musteriListesi!.KolonEkle(nameof(MusteriOzeti.RiskLimiti), "Limit", 110, Ekran.ParaBicimi);

        var tamamla = Ekran.Dugme("SATIŞI TAMAMLA", "icon%20builder/shopping_shoppingcart", SatisiTamamla);
        tamamla.AutoSize = false;
        tamamla.Dock = DockStyle.Bottom;
        tamamla.Height = Ekran.Px(64);
        tamamla.Appearance.Font = new Font("Segoe UI", 15, FontStyle.Bold);
        var cikar = Ekran.Dugme("Seçili satırı çıkar", "icon%20builder/actions_trash", () => _sepetGorunum.DeleteSelectedRows());
        cikar.Dock = DockStyle.Top;
        _toplam.Dock = DockStyle.Fill;
        _toplam.AutoSizeMode = LabelAutoSizeMode.None;
        _toplam.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Far;

        var odemePaneli = new PanelControl { Dock = DockStyle.Bottom, Height = Ekran.Px(290), BorderStyle = BorderStyles.NoBorder };
        odemePaneli.Controls.AddRange([_toplam, tamamla, _musteri, Bosluk(), _odeme, Bosluk(), cikar, Bosluk()]);

        var bolme = new SplitContainerControl { Dock = DockStyle.Fill, FixedPanel = SplitFixedPanel.None };
        bolme.Panel1.Controls.AddRange([_urunKontrol, Bosluk(), _arama]);
        bolme.Panel2.Controls.AddRange([_sepetKontrol, odemePaneli]);
        bolme.SizeChanged += (_, _) => bolme.SplitterPosition = bolme.Width * 46 / 100;
        Controls.Add(bolme);
        ToplamiYaz();
    }

    private static Control Bosluk() => new Panel { Dock = DockStyle.Top, Height = Ekran.Px(8) };

    public override void Yenile() => Ekran.Dene(() =>
    {
        _urunler = Uygulama.Urunler.Listele();
        _musteri.Properties.DataSource = Uygulama.Musteriler.Listele();
        UrunleriFiltrele();
        _arama.Focus();
    });

    private void UrunleriFiltrele()
    {
        string aranan = TurkceMetin.Sadelestir(_arama.Text);
        _urunKontrol.DataSource = _urunler.Where(u => u.AramaMetni.Contains(aranan)).ToList();
    }

    private void SepeteEkle()
    {
        if (_urunGorunum.GetFocusedRow() is not UrunOzeti secilen) return;
        _sepetGorunum.CloseEditor();

        // Aynı ürün tekrar seçilirse yeni satır açılmaz, miktarı artar. Palet ya da m² seçilmiş satıra dokunulmaz.
        int sira = _sepet.ToList().FindIndex(k => k.Urun.Id == secilen.Id && k.Birim == k.Urun.AnaBirim);
        if (sira >= 0)
        {
            _sepet[sira].Miktar++;
            _sepet.ResetItem(sira); // ızgaraya ve toplama "bu satır değişti" der
        }
        else if (Ekran.Dene(() => _sepet.Add(new SepetKalemi(Uygulama.Urunler.Getir(secilen.Id), Uygulama.Satislar.FiyatHesapla))))
            sira = _sepet.Count - 1;
        _sepetGorunum.FocusedRowHandle = sira;
        _arama.Text = "";
    }

    /// <summary>Her ürünün birimleri farklı: yapıştırıcıda torba/palet, süpürgelikte boy/paket, seramikte kutu/m².</summary>
    private void BirimleriDoldur()
    {
        if (_sepetGorunum.ActiveEditor is not ComboBoxEdit kutu || _sepetGorunum.GetFocusedRow() is not SepetKalemi kalem) return;
        kutu.Properties.Items.Clear();
        kutu.Properties.Items.AddRange(kalem.Urun.Birimler.ToArray());
    }

    /// <summary>Hatalı miktar hücreden çıkmadan yakalanır; mesajı iş kuralının kendisi verir.</summary>
    private void HucreyiDogrula(object? gonderen, BaseContainerValidateEditorEventArgs e)
    {
        if (_sepetGorunum.GetFocusedRow() is not SepetKalemi kalem) return;
        try
        {
            bool birimSutunu = _sepetGorunum.FocusedColumn.FieldName == nameof(SepetKalemi.Birim);
            decimal miktar = birimSutunu ? kalem.Miktar : Convert.ToDecimal(e.Value);
            string birim = birimSutunu ? e.Value?.ToString() ?? "" : kalem.Birim;
            Uygulama.Satislar.FiyatHesapla(kalem.Urun, miktar, birim);
        }
        catch (IsKuraliHatasi hata)
        {
            e.Valid = false;
            e.ErrorText = hata.Message;
        }
    }

    private void ToplamiYaz() => _toplam.Text = _sepet.Sum(k => k.Tutar).ToString(Ekran.ParaBicimi);

    private void SatisiTamamla()
    {
        _sepetGorunum.CloseEditor();
        if (_sepetGorunum.HasColumnErrors || !_sepetGorunum.UpdateCurrentRow()) return;

        int satisId = 0;
        bool tamam = Ekran.Dene(() => satisId = Uygulama.Satislar.SatisYap(
            (OdemeTuru)_odeme.EditValue,
            _musteri.EditValue as int?,
            _sepet.Select(k => new SepetSatiri(k.Urun.Id, k.Miktar, k.Birim)).ToList()));
        if (!tamam) return; // sepet olduğu gibi kalır, kullanıcı düzeltir

        _sepet.Clear();
        _odeme.SelectedIndex = 0;
        _musteri.EditValue = null;
        Yenile();
        if (Ekran.Onayla("Satış kaydedildi. Fiş gösterilsin mi?")) SatislarSayfasi.FisGoster(Uygulama, satisId);
    }
}
