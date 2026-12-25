using YapiStok.Core.Hatalar;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.Core.Varliklar;

public enum Rol { Patron = 1, SatisElemani = 2, Depocu = 3 }

/// <summary>Programa giren kişi. Şifrenin kendisi hiçbir yerde saklanmaz, yalnızca özeti (hash) tutulur.</summary>
public class Kullanici : TemelVarlik
{
    public const int EnAzSifreUzunlugu = 6;

    private string _adSoyad = "";

    private Kullanici() { }

    public Kullanici(string kullaniciAdi, string adSoyad, Rol rol, string sifre)
    {
        KullaniciAdi = Dogrula.BosOlmasin(kullaniciAdi, "Kullanıcı adı").ToLowerInvariant();
        AdSoyad = adSoyad;
        Rol = rol;
        SifreBelirle(sifre);
    }

    public string KullaniciAdi { get; private set; } = "";

    public string AdSoyad
    {
        get => _adSoyad;
        set => _adSoyad = Dogrula.BosOlmasin(value, "Ad soyad");
    }

    public Rol Rol { get; set; }

    public string SifreOzeti { get; private set; } = "";

    // Yetkiler tek yerde: ekranlar ve servisler rolü değil, bu soruları sorar.
    public bool MaliyetGorebilir => Rol == Rol.Patron;
    public bool SatisYapabilir => Rol is Rol.Patron or Rol.SatisElemani;
    public bool StokIsleyebilir => Rol is Rol.Patron or Rol.Depocu;
    public bool Yonetebilir => Rol == Rol.Patron;

    public void SifreBelirle(string sifre)
    {
        if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < EnAzSifreUzunlugu)
            throw new DogrulamaHatasi($"Şifre en az {EnAzSifreUzunlugu} karakter olmalı.");
        SifreOzeti = SifreOzetleyici.Ozetle(sifre);
    }

    public bool SifreDogruMu(string sifre) => SifreOzetleyici.Dogrula(sifre, SifreOzeti);
}
