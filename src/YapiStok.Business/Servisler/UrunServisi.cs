using YapiStok.Business.Modeller;
using YapiStok.Core.Arayuzler;
using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.Business.Servisler;

/// <summary>Ürün ve kategori kartları (ekle / listele / güncelle / sil).</summary>
public class UrunServisi(IIsBirimiFabrikasi fabrika, Oturum oturum) : TemelServis(fabrika, oturum)
{
    public List<UrunOzeti> Listele(bool pasiflerDahil = false)
    {
        bool maliyetGorur = Oturum.Kullanici.MaliyetGorebilir;
        using var isBirimi = Fabrika.Oku();

        var stoklar = isBirimi.Repository<StokHareketi>().Sorgu()
            .GroupBy(h => h.UrunId)
            .Select(g => new { UrunId = g.Key, Stok = g.Sum(h => h.Etki) })
            .ToDictionary(x => x.UrunId, x => x.Stok);

        return isBirimi.Repository<Urun>().Sorgu(u => u.Kategori)
            .Where(u => u.Aktif || pasiflerDahil)
            .AsEnumerable()
            .OrderBy(u => u.Ad) // bellekte sıralanır: SQLite Türkçe alfabeyi bilmez (İ, Ç sona kalırdı)
            .Select(u => OzetOlustur(u, stoklar.GetValueOrDefault(u.Id), maliyetGorur))
            .ToList();
    }

    private static UrunOzeti OzetOlustur(Urun urun, decimal stok, bool maliyetGorur)
    {
        // Listede hangi alt sınıfın olduğunu bilmiyoruz; her ürün kendi birimlerini kendisi söylüyor.
        string aciklama = string.Join(" · ", urun.Birimler.Select(b => $"{urun.AnaBirimdenCevir(stok, b):#,##0.##} {b}"));

        return new UrunOzeti(urun.Id, urun.Ad, urun.Kategori?.Ad ?? "", urun.TurAdi, stok, urun.AnaBirim, aciklama,
            urun.KritikStok, urun.SatisFiyati,
            maliyetGorur ? urun.OrtalamaMaliyet : null,
            maliyetGorur ? Math.Round(stok * urun.OrtalamaMaliyet, 2, MidpointRounding.AwayFromZero) : null,
            urun.Aktif, TurkceMetin.Sadelestir($"{urun.Ad} {urun.Kategori?.Ad}"));
    }

    public Urun Getir(int id)
    {
        using var isBirimi = Fabrika.Oku();
        return isBirimi.Repository<Urun>().Getir(id);
    }

    public int Ekle(Urun urun)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "ürün ekleme");
        using var isBirimi = Fabrika.Yaz();
        AdKontrolu(isBirimi, urun.Ad, urun.Id);
        isBirimi.Repository<Urun>().Ekle(urun);
        isBirimi.Kaydet();
        return urun.Id;
    }

    /// <summary>Kaydı bulur, verilen değişikliği uygular ve kaydeder.</summary>
    public void Guncelle(int id, Action<Urun> degisiklik)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "ürün düzenleme");
        using var isBirimi = Fabrika.Yaz();
        var urun = isBirimi.Repository<Urun>().Getir(id);
        degisiklik(urun);
        AdKontrolu(isBirimi, urun.Ad, id);
        isBirimi.Kaydet();
    }

    /// <summary>"Sil" düğmesi: kayıt durur, listeden kalkar. Pasifse geri getirir.</summary>
    public void AktifligiDegistir(int id)
        => Guncelle(id, u => { if (u.Aktif) u.PasifeAl(); else u.AktifeAl(); });

    /// <summary>Bir kategorideki (null ise bütün) aktif ürünlere yüzde zam yapar. Hepsi tek seferde kaydedilir.</summary>
    /// <returns>Fiyatı değişen ürün sayısı.</returns>
    public int TopluZam(int? kategoriId, decimal yuzde)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "toplu zam");
        Dogrula.Pozitif(yuzde, "Zam oranı");
        Dogrula.Aralikta(yuzde, 0, 200, "Zam oranı (%)");

        using var isBirimi = Fabrika.Yaz();
        var urunler = isBirimi.Repository<Urun>().Sorgu()
            .Where(u => u.Aktif && (kategoriId == null || u.KategoriId == kategoriId)).ToList();
        if (urunler.Count == 0) throw new IsKuraliHatasi("Bu kategoride ürün yok, fiyat değişmedi.");

        foreach (var urun in urunler) urun.ZamYap(yuzde);
        isBirimi.Kaydet();
        return urunler.Count;
    }

    private static void AdKontrolu(IIsBirimi isBirimi, string ad, int haricId)
    {
        if (AdVar(isBirimi.Repository<Urun>().Sorgu().Where(u => u.Id != haricId).Select(u => u.Ad), ad))
            throw new DogrulamaHatasi($"\"{ad}\" adında bir ürün zaten var.");
    }

    // ---- Kategoriler ----

    public List<Kategori> Kategoriler(bool pasiflerDahil = false)
    {
        using var isBirimi = Fabrika.Oku();
        return isBirimi.Repository<Kategori>().Sorgu().Where(k => k.Aktif || pasiflerDahil)
            .AsEnumerable().OrderBy(k => k.Ad).ToList();
    }

    public int KategoriEkle(string ad)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "kategori ekleme");
        var yeni = new Kategori(ad);
        using var isBirimi = Fabrika.Yaz();
        KategoriAdKontrolu(isBirimi, yeni.Ad, 0);
        isBirimi.Repository<Kategori>().Ekle(yeni);
        isBirimi.Kaydet();
        return yeni.Id;
    }

    public void KategoriGuncelle(int id, string ad)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "kategori düzenleme");
        using var isBirimi = Fabrika.Yaz();
        var kategori = isBirimi.Repository<Kategori>().Getir(id);
        kategori.Ad = ad;
        KategoriAdKontrolu(isBirimi, kategori.Ad, id);
        isBirimi.Kaydet();
    }

    public void KategoriAktifligiDegistir(int id)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "kategori silme");
        using var isBirimi = Fabrika.Yaz();
        var kategori = isBirimi.Repository<Kategori>().Getir(id);
        if (kategori.Aktif)
        {
            if (isBirimi.Repository<Urun>().Sorgu().Any(u => u.KategoriId == id && u.Aktif))
                throw new IsKuraliHatasi($"\"{kategori.Ad}\" kategorisinde ürün var. Önce ürünleri başka kategoriye taşı.");
            kategori.PasifeAl();
        }
        else kategori.AktifeAl();
        isBirimi.Kaydet();
    }

    private static void KategoriAdKontrolu(IIsBirimi isBirimi, string ad, int haricId)
    {
        if (AdVar(isBirimi.Repository<Kategori>().Sorgu().Where(k => k.Id != haricId).Select(k => k.Ad), ad))
            throw new DogrulamaHatasi($"\"{ad}\" kategorisi zaten var.");
    }

    /// <summary>"Çimento", "çimento" ve "CIMENTO" aynı ad sayılır; yoksa aynı ürün iki kez açılırdı.</summary>
    private static bool AdVar(IEnumerable<string> kayitliAdlar, string ad)
    {
        string aranan = TurkceMetin.Sadelestir(ad);
        return kayitliAdlar.Any(k => TurkceMetin.Sadelestir(k) == aranan);
    }
}
