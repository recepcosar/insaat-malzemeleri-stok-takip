using YapiStok.Core.Arayuzler;
using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;

namespace YapiStok.Business.Servisler;

public class KullaniciServisi(IIsBirimiFabrikasi fabrika, Oturum oturum) : TemelServis(fabrika, oturum)
{
    /// <summary>Hiç kullanıcı yoksa program ilk kez açılıyordur; kodun içinde hazır şifre bulunmaz.</summary>
    public bool IlkKurulumGerekli()
    {
        using var isBirimi = Fabrika.Oku();
        return !isBirimi.Repository<Kullanici>().Sorgu().Any();
    }

    /// <summary>İlk kurulum: patron hesabı ve hazır kategoriler birlikte kaydedilir.</summary>
    public void IlkPatronuOlustur(string kullaniciAdi, string adSoyad, string sifre)
    {
        using var isBirimi = Fabrika.Yaz();
        var depo = isBirimi.Repository<Kullanici>();
        if (depo.Sorgu().Any()) throw new IsKuraliHatasi("İlk kurulum zaten yapılmış.");
        depo.Ekle(new Kullanici(kullaniciAdi, adSoyad, Rol.Patron, sifre));
        foreach (string ad in Kategori.Hazirlar) isBirimi.Repository<Kategori>().Ekle(new Kategori(ad));
        isBirimi.Kaydet();
    }

    public Kullanici GirisYap(string kullaniciAdi, string sifre)
    {
        string aranan = (kullaniciAdi ?? "").Trim().ToLowerInvariant();
        using var isBirimi = Fabrika.Oku();
        var kullanici = isBirimi.Repository<Kullanici>().Sorgu().FirstOrDefault(k => k.KullaniciAdi == aranan && k.Aktif);

        // Hangisinin yanlış olduğu söylenmez; kötü niyetli birine ipucu verilmez.
        if (kullanici is null || !kullanici.SifreDogruMu(sifre ?? ""))
            throw new IsKuraliHatasi("Kullanıcı adı veya şifre yanlış.");

        Oturum.Ac(kullanici);
        return kullanici;
    }

    public List<Kullanici> Listele()
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "kullanıcıları görme");
        using var isBirimi = Fabrika.Oku();
        return isBirimi.Repository<Kullanici>().Sorgu().OrderBy(k => k.KullaniciAdi).ToList();
    }

    public void Ekle(string kullaniciAdi, string adSoyad, Rol rol, string sifre)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "kullanıcı ekleme");
        var yeni = new Kullanici(kullaniciAdi, adSoyad, rol, sifre);
        using var isBirimi = Fabrika.Yaz();
        var depo = isBirimi.Repository<Kullanici>();
        if (depo.Sorgu().Any(k => k.KullaniciAdi == yeni.KullaniciAdi))
            throw new DogrulamaHatasi($"\"{yeni.KullaniciAdi}\" kullanıcı adı zaten var.");
        depo.Ekle(yeni);
        isBirimi.Kaydet();
    }

    /// <param name="yeniSifre">Boş bırakılırsa şifre değişmez.</param>
    public void Guncelle(int id, string adSoyad, Rol rol, string? yeniSifre)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "kullanıcı düzenleme");
        if (id == Oturum.Kullanici.Id && rol != Rol.Patron)
            throw new IsKuraliHatasi("Kendi patron yetkini kaldıramazsın.");

        using var isBirimi = Fabrika.Yaz();
        var kullanici = isBirimi.Repository<Kullanici>().Getir(id);
        kullanici.AdSoyad = adSoyad;
        kullanici.Rol = rol;
        if (!string.IsNullOrEmpty(yeniSifre)) kullanici.SifreBelirle(yeniSifre);
        isBirimi.Kaydet();
    }

    public void AktifligiDegistir(int id)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "kullanıcı silme");
        if (id == Oturum.Kullanici.Id) throw new IsKuraliHatasi("Kendi kullanıcını silemezsin.");
        using var isBirimi = Fabrika.Yaz();
        var kullanici = isBirimi.Repository<Kullanici>().Getir(id);
        if (kullanici.Aktif) kullanici.PasifeAl(); else kullanici.AktifeAl();
        isBirimi.Kaydet();
    }
}
