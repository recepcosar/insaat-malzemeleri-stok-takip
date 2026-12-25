using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace YapiStok.UI.Ortak;

/// <summary>
/// Yürüyen toplamlı döküm pencerelerinin atası: müşteri ekstresi ve stok kartı.
/// Üstte toplamın nereden geldiği yazar, altta satırlar durur. Yanlış kayıt silinmez, ters kayıtla iptal edilir.
/// </summary>
public abstract class DokumFormu<T> : XtraForm where T : class
{
    private readonly GridControl _kontrol;
    private readonly LabelControl _aciklama = Ekran.Etiket("", 12, kalin: true);
    private readonly string _iptalAdi;
    private bool _degisti;

    protected DokumFormu(Uygulama uygulama, string baslik, string iptalAdi)
    {
        Uygulama = uygulama;
        _iptalAdi = iptalAdi;
        Text = baslik;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(Ekran.Px(980), Ekran.Px(560));
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        ShowInTaskbar = false;

        (_kontrol, Gorunum) = Izgara.Olustur();
        _aciklama.Dock = DockStyle.Top;
        _aciklama.Padding = new Padding(Ekran.Px(10));
        Controls.AddRange([_kontrol, _aciklama]);

        if (uygulama.Oturum.Kullanici.Yonetebilir)
        {
            var iptal = Ekran.Dugme($"{iptalAdi} iptal et", "icon%20builder/actions_undo", IptalTiklandi);
            iptal.Dock = DockStyle.Bottom;
            Controls.Add(iptal);
            Gorunum.FocusedRowObjectChanged += (_, _) =>
            {
                iptal.Enabled = Secili is { } satir && IptalEdilebilir(satir);
                iptal.Text = iptal.Enabled ? $"{iptalAdi} iptal et" : $"{iptalAdi} iptal etmek için listeden seç";
            };
        }
        // Bir şey iptal edildiyse arkadaki liste de yenilensin.
        FormClosing += (_, _) => { if (_degisti) DialogResult = DialogResult.OK; };
    }

    protected Uygulama Uygulama { get; }
    protected GridView Gorunum { get; }
    private T? Secili => Gorunum.GetFocusedRow() as T;

    protected abstract List<T> VeriGetir();
    /// <summary>Toplamın nasıl oluştuğunu anlatan cümle.</summary>
    protected abstract string Aciklama(List<T> satirlar);
    protected abstract bool IptalEdilebilir(T satir);
    protected abstract void IptalEt(T satir, string neden);

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Doldur();
    }

    private void Doldur() => Ekran.Dene(() =>
    {
        var satirlar = VeriGetir();
        _kontrol.DataSource = satirlar;
        _aciklama.Text = Aciklama(satirlar);
        Gorunum.MoveLast(); // en son hareket görünsün
    });

    private void IptalTiklandi()
    {
        if (Secili is not { } satir) return;
        string? neden = Ekran.MetinSor($"{_iptalAdi} iptal et", "Neden iptal ediliyor?");
        if (neden is null || !Ekran.Dene(() => IptalEt(satir, neden))) return;
        _degisti = true;
        Doldur();
    }
}
