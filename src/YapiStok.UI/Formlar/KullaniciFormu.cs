using DevExpress.XtraEditors;
using YapiStok.Business.Modeller;
using YapiStok.Core.Varliklar;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Formlar;

public class KullaniciFormu : TemelKartFormu
{
    private readonly Uygulama _uygulama;
    private readonly Kullanici? _mevcut;
    private readonly TextEdit _ad = MetinKutusu();
    private readonly TextEdit _adSoyad = MetinKutusu();
    private readonly ComboBoxEdit _rol = SecimKutusu(Enum.GetValues<Rol>().Select(r => r.Metin()));
    private readonly TextEdit _sifre = MetinKutusu(sifre: true);

    public KullaniciFormu(Uygulama uygulama, Kullanici? mevcut = null)
        : base(mevcut is null ? "Yeni kullanıcı" : "Kullanıcıyı düzenle", genislik: 500)
    {
        _uygulama = uygulama;
        _mevcut = mevcut;
        SatirEkle("Kullanıcı adı", _ad);
        SatirEkle("Ad soyad", _adSoyad);
        SatirEkle("Rol", _rol);
        SatirEkle(mevcut is null ? "Şifre (en az 6 karakter)" : "Yeni şifre (boşsa değişmez)", _sifre);
        if (mevcut is null) return;
        _ad.Text = mevcut.KullaniciAdi;
        _ad.Enabled = false;
        _adSoyad.Text = mevcut.AdSoyad;
        _rol.SelectedIndex = Array.IndexOf(Enum.GetValues<Rol>(), mevcut.Rol);
    }

    protected override void KaydetIslemi()
    {
        Rol rol = Enum.GetValues<Rol>()[_rol.SelectedIndex];
        if (_mevcut is null) _uygulama.Kullanicilar.Ekle(_ad.Text, _adSoyad.Text, rol, _sifre.Text);
        else _uygulama.Kullanicilar.Guncelle(_mevcut.Id, _adSoyad.Text, rol, _sifre.Text);
    }
}
