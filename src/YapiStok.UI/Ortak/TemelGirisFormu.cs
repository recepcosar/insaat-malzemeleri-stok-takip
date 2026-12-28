using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace YapiStok.UI.Ortak;

/// <summary>
/// Program açılırken gelen pencerelerin (giriş, ilk kurulum) atası: solda tuğla duvar, sağda kutular ve tek büyük düğme.
/// Alt sınıf kutularını ekler ve <see cref="TamamIslemi"/> metodunu doldurur.
/// </summary>
public abstract class TemelGirisFormu : XtraForm
{
    private readonly TableLayoutPanel _sag = new() { Dock = DockStyle.Fill, ColumnCount = 1 };
    private readonly LabelControl _uyari = Ekran.Etiket("");
    private readonly SimpleButton _tamam;

    protected TemelGirisFormu(string pencereAdi, string baslik, string aciklama, string tamamMetni)
    {
        Text = pencereAdi;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        Temalar.ModernGorunum(this);

        _uyari.AutoSizeMode = LabelAutoSizeMode.None;
        _uyari.Dock = DockStyle.Top;
        _uyari.Height = Ekran.Px(44); // yeri hep ayrılı durur, uyarı çıkınca kutular kaymaz
        _uyari.Appearance.ForeColor = DXSkinColors.ForeColors.Critical;
        _uyari.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _uyari.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        _tamam = new SimpleButton { Text = tamamMetni, Dock = DockStyle.Top, Height = Ekran.Px(46), Margin = Padding.Empty };
        _tamam.Appearance.BackColor = DXSkinColors.FillColors.Primary;
        _tamam.Appearance.FontSizeDelta = 1;
        _tamam.Appearance.FontStyleDelta = FontStyle.Bold;
        _tamam.Click += (_, _) => TamamTiklandi();
        AcceptButton = _tamam; // Enter

        _sag.Padding = new Padding(Ekran.Px(44), Ekran.Px(34), Ekran.Px(44), Ekran.Px(36));
        _sag.Controls.Add(Ekran.Etiket(baslik, 20f, kalin: true));
        var altBaslik = Ekran.Etiket(aciklama);
        altBaslik.Margin = new Padding(0, 0, 0, Ekran.Px(18));
        _sag.Controls.Add(altBaslik);

        Controls.Add(_sag);
        Controls.Add(new TuglaDuvarPaneli { Dock = DockStyle.Left, Width = Ekran.Px(330) });
    }

    /// <summary>Girilenleri servise gönderir. Kural hatası fırlarsa mesajı düğmenin üstünde görünür, pencere açık kalır.</summary>
    protected abstract void TamamIslemi();

    private void TamamTiklandi()
    {
        _uyari.Text = "";
        if (Ekran.Dene(TamamIslemi, mesaj => _uyari.Text = mesaj)) DialogResult = DialogResult.OK;
    }

    protected TextEdit KutuEkle(string etiket, string simge, bool sifre = false)
    {
        var ad = Ekran.Etiket(etiket);
        ad.Margin = new Padding(0, 0, 0, Ekran.Px(4));

        var kutu = new ButtonEdit { Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, Ekran.Px(12)) };
        kutu.Properties.AutoHeight = false;
        kutu.Height = Ekran.Px(42);
        kutu.Properties.AccessibleName = etiket;
        kutu.Properties.ContextImageOptions.SvgImage = Ekran.Simge(simge);
        kutu.Properties.ContextImageOptions.SvgImageSize = new Size(Ekran.Px(20), Ekran.Px(20));
        kutu.Properties.Buttons.Clear();
        if (sifre) SifreKutusuYap(kutu);

        _sag.Controls.Add(ad);
        _sag.Controls.Add(kutu);
        return kutu;
    }

    /// <summary>Yazılanı gizler, sağına göz düğmesi koyar.</summary>
    private static void SifreKutusuYap(ButtonEdit kutu)
    {
        var goz = new EditorButton(ButtonPredefines.Glyph) { ToolTip = "Şifreyi göster / gizle" };
        goz.ImageOptions.SvgImageSize = new Size(Ekran.Px(20), Ekran.Px(20));
        kutu.Properties.Buttons.Add(goz);
        Gizle(true);
        kutu.ButtonClick += (_, _) => Gizle(!kutu.Properties.UseSystemPasswordChar);

        void Gizle(bool gizli)
        {
            kutu.Properties.UseSystemPasswordChar = gizli;
            goz.ImageOptions.SvgImage = Ekran.Simge(gizli ? "icon%20builder/security_visibility" : "icon%20builder/security_visibilityoff");
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _sag.Controls.Add(_uyari); // kutular alt sınıfta eklendiği için uyarı ve düğme en sona burada konur
        _sag.Controls.Add(_tamam);

        int gereken = _sag.PreferredSize.Height, yukseklik = Math.Max(Ekran.Px(490), gereken);
        _sag.Padding += new Padding(0, (yukseklik - gereken) / 2, 0, 0); // az kutu varsa ortada dursun
        ClientSize = new Size(Ekran.Px(800), yukseklik);
        CenterToScreen();
    }

    protected override bool ProcessDialogKey(Keys tus)
    {
        if (tus != Keys.Escape) return base.ProcessDialogKey(tus);
        DialogResult = DialogResult.Cancel;
        return true;
    }
}
