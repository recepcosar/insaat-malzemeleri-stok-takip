using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.UI.Ortak;

/// <summary>
/// Liste ekranlarının ortak atası (generic + soyut sınıf). Arama, yenileme ve Excel'e aktarma burada
/// BİR KEZ yazıldı; ürün, müşteri, satış… ekranları yalnızca kendilerine özel kısmı yazar.
/// </summary>
/// <typeparam name="T">Listede gösterilen satır türü.</typeparam>
public abstract class TemelListeSayfasi<T> : TemelSayfa where T : class
{
    private readonly FlowLayoutPanel _dugmeler = new() { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly TextEdit _arama = new() { Width = Ekran.Px(260), Margin = new Padding(0, Ekran.Px(4), Ekran.Px(8), Ekran.Px(8)) };
    private readonly LabelControl _altBilgi = Ekran.Etiket("");
    private List<T> _veri = [];

    protected TemelListeSayfasi(Uygulama uygulama, string baslik) : base(uygulama, baslik)
    {
        (Kontrol, Gorunum) = Izgara.Olustur();
        _altBilgi.Dock = DockStyle.Bottom;
        _altBilgi.Padding = new Padding(Ekran.Px(4), Ekran.Px(8), 0, 0);

        var ust = new PanelControl { Dock = DockStyle.Top, AutoSize = true, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        ust.Controls.Add(_dugmeler);
        Controls.Add(Kontrol);
        Controls.Add(_altBilgi);
        Controls.Add(ust);

        _arama.Properties.NullValuePrompt = "Ara… (cimento yazman yeterli)";
        _arama.EditValueChanged += (_, _) => Filtrele();
        _dugmeler.Controls.Add(_arama);

        Gorunum.DoubleClick += (_, _) => { if (Secili is not null) CiftTiklandi(); };
        Gorunum.FocusedRowObjectChanged += (_, _) => SecimDegisti();
    }

    protected GridControl Kontrol { get; }
    protected GridView Gorunum { get; }

    /// <summary>Listede üzerinde durulan satır.</summary>
    protected T? Secili => Gorunum.GetFocusedRow() as T;

    protected abstract List<T> VeriGetir();
    protected abstract string AramaMetni(T satir);

    protected virtual string AltBilgi(List<T> gorunenler) => $"{gorunenler.Count} kayıt";
    protected virtual void CiftTiklandi() { }
    protected virtual void SecimDegisti() { }

    protected void KontrolEkle(Control kontrol) => _dugmeler.Controls.Add(kontrol);

    protected void DugmeEkle(string metin, string simge, Action tikla) => KontrolEkle(Ekran.Dugme(metin, simge, tikla));

    /// <summary>Seçili satır isteyen düğme. Satır seçilmemişse uyarır.</summary>
    protected void SatirDugmesiEkle(string metin, string simge, Action<T> islem)
        => DugmeEkle(metin, simge, () =>
        {
            if (Secili is T satir) islem(satir);
            else Ekran.Bilgi("Önce listeden bir satır seç.");
        });

    /// <summary>"Pasifleri göster" kutusu: silinen (pasife alınan) kayıtları da listeler.</summary>
    protected CheckEdit PasifKutusuEkle()
    {
        var kutu = new CheckEdit { Text = "Pasifleri göster", Width = Ekran.Px(170), Margin = new Padding(0, Ekran.Px(8), 0, 0) };
        kutu.CheckedChanged += (_, _) => Yenile();
        KontrolEkle(kutu);
        return kutu;
    }

    /// <summary>Pencereyi açar; "Kaydet" ile kapandıysa listeyi yeniler.</summary>
    protected void FormAc(XtraForm form)
    {
        using (form)
            if (form.ShowDialog(this) == DialogResult.OK) Yenile();
    }

    protected void ExcelDugmesiEkle() => DugmeEkle("Excel", "export/exporttoxlsx", ExceleAktar);

    public override void Yenile() => Ekran.Dene(() =>
    {
        _veri = VeriGetir();
        Filtrele();
    });

    private void Filtrele()
    {
        string aranan = TurkceMetin.Sadelestir(_arama.Text);
        var gorunenler = _veri.Where(x => AramaMetni(x).Contains(aranan)).ToList();
        int satir = Gorunum.FocusedRowHandle;
        Kontrol.DataSource = gorunenler;
        if (satir > 0 && satir < gorunenler.Count) Gorunum.FocusedRowHandle = satir;
        _altBilgi.Text = AltBilgi(gorunenler);
        SecimDegisti();
    }

    private void ExceleAktar()
    {
        using var pencere = new XtraSaveFileDialog
        {
            Filter = "Excel dosyası (*.xlsx)|*.xlsx",
            FileName = $"{Baslik} {DateTime.Today:yyyy-MM-dd}.xlsx"
        };
        if (pencere.ShowDialog() != DialogResult.OK) return;
        if (Ekran.Dene(() => Kontrol.ExportToXlsx(pencere.FileName)))
            Ekran.Bilgi("Liste Excel dosyasına aktarıldı.");
    }
}
