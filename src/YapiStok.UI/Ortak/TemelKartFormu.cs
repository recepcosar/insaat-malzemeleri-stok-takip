using DevExpress.XtraEditors;
using DevExpress.XtraLayout;

namespace YapiStok.UI.Ortak;

/// <summary>
/// Ekleme/düzenleme pencerelerinin atası. "Kaydet"e basınca ne olacağının iskeleti burada (Şablon Metot deseni):
/// alt sınıf yalnızca <see cref="KaydetIslemi"/> metodunu doldurur, hata gösterme ve kapanma ortaktır.
/// </summary>
public abstract class TemelKartFormu : XtraForm
{
    private readonly LayoutControl _yerlesim = new() { Dock = DockStyle.Fill };
    private readonly int _genislik;

    protected TemelKartFormu(string baslik, string kaydetMetni = "Kaydet", int genislik = 460)
    {
        _genislik = genislik;
        Text = baslik;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;

        var kaydet = Ekran.Dugme(kaydetMetni, "outlook%20inspired/save", KaydetTiklandi);
        var vazgec = Ekran.Dugme("Vazgeç", "outlook%20inspired/cancel", () => DialogResult = DialogResult.Cancel);
        kaydet.Appearance.FontStyleDelta = FontStyle.Bold;
        AcceptButton = kaydet;
        CancelButton = vazgec;

        var alt = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(Ekran.Px(12), Ekran.Px(4), Ekran.Px(4), Ekran.Px(4))
        };
        alt.Controls.AddRange([kaydet, vazgec]);
        _yerlesim.AllowCustomization = false;
        _yerlesim.Root.GroupBordersVisible = false;
        _yerlesim.Root.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        Controls.Add(_yerlesim);
        Controls.Add(alt);
    }

    /// <summary>Girilenleri servise gönderir. Kural hatası fırlarsa pencere açık kalır, kullanıcı düzeltir.</summary>
    protected abstract void KaydetIslemi();

    private void KaydetTiklandi()
    {
        if (Ekran.Dene(KaydetIslemi)) DialogResult = DialogResult.OK;
    }

    protected LayoutControlItem SatirEkle(string etiket, Control kontrol)
    {
        var satir = _yerlesim.Root.AddItem(etiket, kontrol);
        satir.TextVisible = etiket.Length > 0;
        return satir;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        BoyutuAyarla();
    }

    /// <summary>Pencereyi içindeki satırlara göre boylandırır.</summary>
    protected void BoyutuAyarla()
    {
        int altYukseklik = Controls.OfType<FlowLayoutPanel>().First().Height;
        ClientSize = new Size(Ekran.Px(_genislik), _yerlesim.Root.MinSize.Height + altYukseklik + Ekran.Px(8));
    }

    // ---- Sık kullanılan giriş kutuları ----

    protected static TextEdit MetinKutusu(string? deger = "", bool sifre = false)
    {
        var kutu = new TextEdit { Text = deger ?? "" };
        kutu.Properties.UseSystemPasswordChar = sifre;
        return kutu;
    }

    protected static SpinEdit SayiKutusu(decimal deger = 0, string bicim = "n2")
    {
        var kutu = new SpinEdit { Value = deger };
        kutu.Properties.MinValue = 0;
        kutu.Properties.MaxValue = 100_000_000;
        kutu.Properties.Mask.EditMask = bicim;
        kutu.Properties.Mask.UseMaskAsDisplayFormat = true;
        return kutu;
    }

    protected static ComboBoxEdit SecimKutusu(IEnumerable<string> secenekler)
    {
        var kutu = new ComboBoxEdit();
        kutu.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        SecenekleriDoldur(kutu, secenekler);
        return kutu;
    }

    protected static void SecenekleriDoldur(ComboBoxEdit kutu, IEnumerable<string> secenekler)
    {
        kutu.Properties.Items.Clear();
        kutu.Properties.Items.AddRange(secenekler.ToArray());
        kutu.SelectedIndex = kutu.Properties.Items.Count > 0 ? 0 : -1;
    }
}
