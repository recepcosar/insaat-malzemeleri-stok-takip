using DevExpress.XtraEditors;
using YapiStok.Core.Hatalar;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Formlar;

public class GirisFormu : TemelGirisFormu
{
    private readonly Uygulama _uygulama;
    private readonly TextEdit _ad;
    private readonly TextEdit _sifre;

    public GirisFormu(Uygulama uygulama) : base("Giriş", "Hoş geldin", "Devam etmek için giriş yap.", "Giriş yap")
    {
        _uygulama = uygulama;
        _ad = KutuEkle("Kullanıcı adı", "icon%20builder/actions_user");
        _sifre = KutuEkle("Şifre", "icon%20builder/security_lock", sifre: true);
    }

    protected override void TamamIslemi() => _uygulama.Kullanicilar.GirisYap(_ad.Text, _sifre.Text);
}

/// <summary>Program ilk açıldığında patron hesabını kullanıcı kendisi oluşturur; kodda hazır şifre yoktur.</summary>
public class IlkKurulumFormu : TemelGirisFormu
{
    private readonly Uygulama _uygulama;
    private readonly TextEdit _ad;
    private readonly TextEdit _adSoyad;
    private readonly TextEdit _sifre;
    private readonly TextEdit _tekrar;

    public IlkKurulumFormu(Uygulama uygulama)
        : base("İlk kurulum", "İlk kurulum", "Patron hesabını oluştur. Programa bu bilgilerle gireceksin.", "Hesabı oluştur")
    {
        _uygulama = uygulama;
        _ad = KutuEkle("Kullanıcı adı", "icon%20builder/actions_user");
        _adSoyad = KutuEkle("Ad soyad", "icon%20builder/security_personalid");
        _sifre = KutuEkle("Şifre (en az 6 karakter)", "icon%20builder/security_lock", sifre: true);
        _tekrar = KutuEkle("Şifre tekrar", "icon%20builder/security_lock", sifre: true);
    }

    protected override void TamamIslemi()
    {
        if (_sifre.Text != _tekrar.Text) throw new DogrulamaHatasi("İki şifre aynı değil.");
        _uygulama.Kullanicilar.IlkPatronuOlustur(_ad.Text, _adSoyad.Text, _sifre.Text);
    }
}
