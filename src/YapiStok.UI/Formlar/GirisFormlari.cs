using DevExpress.XtraEditors;
using YapiStok.Core.Hatalar;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Formlar;

public class GirisFormu : TemelKartFormu
{
    private readonly Uygulama _uygulama;
    private readonly TextEdit _ad = MetinKutusu();
    private readonly TextEdit _sifre = MetinKutusu(sifre: true);

    public GirisFormu(Uygulama uygulama) : base($"{Ekran.ProgramAdi} – Giriş", "Giriş yap", 480)
    {
        _uygulama = uygulama;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;
        SatirEkle("Kullanıcı adı", _ad);
        SatirEkle("Şifre", _sifre);
    }

    protected override void KaydetIslemi() => _uygulama.Kullanicilar.GirisYap(_ad.Text, _sifre.Text);
}

/// <summary>Program ilk açıldığında patron hesabını kullanıcı kendisi oluşturur; kodda hazır şifre yoktur.</summary>
public class IlkKurulumFormu : TemelKartFormu
{
    private readonly Uygulama _uygulama;
    private readonly TextEdit _ad = MetinKutusu();
    private readonly TextEdit _adSoyad = MetinKutusu();
    private readonly TextEdit _sifre = MetinKutusu(sifre: true);
    private readonly TextEdit _tekrar = MetinKutusu(sifre: true);

    public IlkKurulumFormu(Uygulama uygulama) : base($"{Ekran.ProgramAdi} – İlk kurulum", "Patron hesabını oluştur", 520)
    {
        _uygulama = uygulama;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;
        SatirEkle("Kullanıcı adı", _ad);
        SatirEkle("Ad soyad", _adSoyad);
        SatirEkle("Şifre (en az 6 karakter)", _sifre);
        SatirEkle("Şifre tekrar", _tekrar);
    }

    protected override void KaydetIslemi()
    {
        if (_sifre.Text != _tekrar.Text) throw new DogrulamaHatasi("İki şifre aynı değil.");
        _uygulama.Kullanicilar.IlkPatronuOlustur(_ad.Text, _adSoyad.Text, _sifre.Text);
    }
}
