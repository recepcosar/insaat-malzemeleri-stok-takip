using DevExpress.XtraEditors;
using YapiStok.Core.Varliklar;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Formlar;

/// <summary>Mal girişi, fire ve sayım pencerelerinin ortak kısmı: hangi ürün, elde ne var.</summary>
public abstract class StokIslemFormu : TemelKartFormu
{
    protected StokIslemFormu(Uygulama uygulama, int urunId, string baslik) : base(baslik, genislik: 500)
    {
        Uygulama = uygulama;
        Urun = uygulama.Urunler.Getir(urunId);
        Birim = SecimKutusu(Urun.Birimler);
        Eldeki = uygulama.Stok.GuncelStok(urunId);
        SatirEkle("Ürün", Ekran.Etiket(Urun.Ad, kalin: true));
        SatirEkle("Eldeki stok", Ekran.Etiket($"{Eldeki:#,##0.##} {Urun.AnaBirim}"));
    }

    protected Uygulama Uygulama { get; }
    protected Urun Urun { get; }
    protected decimal Eldeki { get; }
    protected ComboBoxEdit Birim { get; }
    protected SpinEdit Miktar { get; } = SayiKutusu();
}

public class MalGirisiFormu : StokIslemFormu
{
    private readonly SpinEdit _maliyet = SayiKutusu();
    private readonly TextEdit _aciklama = MetinKutusu();

    public MalGirisiFormu(Uygulama uygulama, int urunId) : base(uygulama, urunId, "Mal girişi")
    {
        SatirEkle("Gelen miktar", Miktar);
        SatirEkle("Birim", Birim);
        var fiyat = SatirEkle("Alış fiyatı", _maliyet);
        SatirEkle("Açıklama", _aciklama);

        // Fiyatın torba için mi palet için mi yazılacağı karışmasın diye etiket seçilen birimi söyler.
        void EtiketiYaz() => fiyat.Text = $"1 {Birim.Text} alış fiyatı (KDV hariç)";
        Birim.SelectedIndexChanged += (_, _) => EtiketiYaz();
        EtiketiYaz();
    }

    protected override void KaydetIslemi()
        => Uygulama.Stok.MalGirisi(Urun.Id, Miktar.Value, Birim.Text, _maliyet.Value, _aciklama.Text);
}

public class FireFormu : StokIslemFormu
{
    private readonly TextEdit _neden = MetinKutusu();

    public FireFormu(Uygulama uygulama, int urunId) : base(uygulama, urunId, "Fire / zayiat")
    {
        SatirEkle("Fire miktarı", Miktar);
        SatirEkle("Birim", Birim);
        SatirEkle("Neden", _neden);
    }

    protected override void KaydetIslemi() => Uygulama.Stok.FireKaydet(Urun.Id, Miktar.Value, Birim.Text, _neden.Text);
}

public class SayimFormu : StokIslemFormu
{
    private readonly TextEdit _neden = MetinKutusu();

    public SayimFormu(Uygulama uygulama, int urunId) : base(uygulama, urunId, "Stok sayımı")
    {
        Miktar.Value = Eldeki;
        SatirEkle($"Sayılan ({Urun.AnaBirim})", Miktar);
        SatirEkle("Fark nedeni", _neden);
    }

    protected override void KaydetIslemi()
    {
        decimal fark = Uygulama.Stok.SayimKaydet(Urun.Id, Miktar.Value, _neden.Text);
        Ekran.Bilgi(fark == 0 ? "Sayım stokla aynı, fark yok." : $"Fark kaydedildi: {fark:+#,##0.##;-#,##0.##} {Urun.AnaBirim}");
    }
}
