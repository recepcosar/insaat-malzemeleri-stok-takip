using DevExpress.XtraEditors;
using YapiStok.Business.Modeller;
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

/// <summary>
/// Bir ürünün bütün hareketleri. Stok hiçbir yerde sayı olarak yazılmaz;
/// ekrandaki stok, buradaki girişlerden çıkışların çıkarılmasıyla bulunur.
/// </summary>
public class StokKartiFormu : DokumFormu<StokKartiSatiri>
{
    private readonly UrunOzeti _urun;

    public StokKartiFormu(Uygulama uygulama, UrunOzeti urun) : base(uygulama, $"Stok kartı – {urun.Ad}", "Mal girişini")
    {
        _urun = urun;
        Gorunum.KolonEkle(nameof(StokKartiSatiri.Tarih), "Tarih", 130, Ekran.TarihBicimi);
        // Biçimdeki üçüncü bölüm sıfır içindir: 0 yerine boş görünür.
        Gorunum.KolonEkle(nameof(StokKartiSatiri.Hareket), "Hareket", 110);
        Gorunum.KolonEkle(nameof(StokKartiSatiri.Giris), "Giriş", 90, "+#,##0.##;;' '");
        Gorunum.KolonEkle(nameof(StokKartiSatiri.Cikis), "Çıkış", 90, "−#,##0.##;;' '");
        Gorunum.KolonEkle(nameof(StokKartiSatiri.Kalan), $"Kalan ({urun.Birim})", 110, Ekran.MiktarBicimi);
        if (uygulama.Oturum.Kullanici.MaliyetGorebilir)
            Gorunum.KolonEkle(nameof(StokKartiSatiri.BirimMaliyet), "Birim maliyet", 110, Ekran.ParaBicimi);
        Gorunum.KolonEkle(nameof(StokKartiSatiri.Aciklama), "Açıklama", 200);
        Gorunum.KolonEkle(nameof(StokKartiSatiri.Kullanici), "Kaydeden", 90);
    }

    protected override List<StokKartiSatiri> VeriGetir() => Uygulama.Stok.StokKarti(_urun.Id);
    protected override bool IptalEdilebilir(StokKartiSatiri s) => s.IptalEdilebilir;
    protected override void IptalEt(StokKartiSatiri s, string neden) => Uygulama.Stok.GirisIptalEt(s.Id, neden);

    protected override string Aciklama(List<StokKartiSatiri> satirlar)
    {
        decimal giris = satirlar.Sum(s => s.Giris), cikis = satirlar.Sum(s => s.Cikis);
        return $"Stok = {giris:#,##0.##} giriş − {cikis:#,##0.##} çıkış = {giris - cikis:#,##0.##} {_urun.Birim}";
    }
}
