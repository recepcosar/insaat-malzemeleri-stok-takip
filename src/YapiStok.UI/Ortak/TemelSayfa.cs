using DevExpress.XtraEditors;

namespace YapiStok.UI.Ortak;

/// <summary>Ana formun sağ tarafında açılan bütün sayfaların atası.</summary>
public abstract class TemelSayfa : XtraUserControl
{
    protected TemelSayfa(Uygulama uygulama, string baslik)
    {
        Uygulama = uygulama;
        Baslik = baslik;
        AutoScaleMode = AutoScaleMode.None; // ölçüler Ekran.Px ile veriliyor
        Dock = DockStyle.Fill;
    }

    protected Uygulama Uygulama { get; }
    public string Baslik { get; }

    /// <summary>Sayfa verisini baştan okur. Her sayfa kendi verisini bilir.</summary>
    public abstract void Yenile();
}
