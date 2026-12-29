using YapiStok.Core.Arayuzler;
using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.Business.Servisler;

/// <summary>
/// Programı denemek için son bir yılın kayıtlarını üretir; gerçek bir işletmenin verisi değildir.
/// Dükkânın bir yılını gün gün oynatır: sabah eksilen mal gelir, gün içinde müşteriler alışveriş yapar, cuma günleri borç ödenir.
/// Ürünler, müşteriler ve işler <see cref="OrnekKatalog"/> içindedir.
/// </summary>
public class OrnekVeriServisi(IIsBirimiFabrikasi fabrika, Oturum oturum) : TemelServis(fabrika, oturum)
{
    private const int GunSayisi = 365;

    /// <summary>Fiyatlar üç ayda bir zamlanır: yılın başında bugünkünün %78'i, sonunda bugünkü fiyat.</summary>
    private static readonly decimal[] DonemFiyatlari = [0.78m, 0.86m, 0.93m, 1m];

    /// <summary>Örnek veri bir kez yüklenir.</summary>
    public bool Yuklenebilir()
    {
        using var isBirimi = Fabrika.Oku();
        return !Yuklenmis(isBirimi);
    }

    private static bool Yuklenmis(IIsBirimi isBirimi)
        => isBirimi.Repository<Urun>().Sorgu().Any(u => u.Ad == OrnekKatalog.IlkUrun);

    /// <param name="tohum">Aynı tohum ve aynı an hep aynı veriyi üretir.</param>
    /// <param name="simdi">Verinin bittiği an; boşsa şu an. Bundan sonrasına kayıt yazılmaz.</param>
    public void Yukle(int tohum = 2026, DateTime? simdi = null)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "örnek veri yükleme");
        using var isBirimi = Fabrika.Yaz();
        if (Yuklenmis(isBirimi)) throw new IsKuraliHatasi("Örnek veri zaten yüklenmiş.");

        var rastgele = new Random(tohum);
        List<UrunTarifi> urunler = UrunleriEkle(isBirimi);
        List<MusteriTarifi> musteriler = OrnekKatalog.Musteriler();
        foreach (var m in musteriler) isBirimi.Repository<Musteri>().Ekle(m.Musteri);
        List<IsTarifi> isler = OrnekKatalog.Isler(urunler);

        var stok = urunler.ToDictionary(u => u, _ => 0m);
        var borc = musteriler.ToDictionary(m => m, _ => 0m);
        var bugunkuFiyat = urunler.ToDictionary(u => u, u => u.Urun.SatisFiyati);
        List<string> kayitliFisler = isBirimi.Repository<Satis>().Sorgu().Select(s => s.FisNo).ToList();

        DateTime son = simdi ?? DateTime.Now, ilkGun = son.Date.AddDays(-GunSayisi);
        for (int gun = 0; gun <= GunSayisi; gun++)
        {
            DateTime tarih = ilkGun.AddDays(gun);
            decimal donem = DonemFiyatlari[gun / 92];
            foreach (var u in urunler) u.Urun.SatisFiyati = Yuvarla(bugunkuFiyat[u] * donem, 5);

            DateTime acilis = tarih.AddHours(8);
            if (Kapali(tarih) || acilis > son) continue;

            foreach (var u in urunler) MalGetir(u, gun, acilis, donem);

            string fisOnEki = $"S{tarih:yyyyMMdd}-";
            int fis = kayitliFisler.Count(f => f.StartsWith(fisOnEki)); // kullanıcının o günkü fişlerinden sonra devam eder
            foreach (var (isi, saat) in GununMusterileri(tarih))
                if (saat <= son && SatisYap(isi, saat, $"{fisOnEki}{fis + 1:0000}")) fis++;

            if (tarih.Day == 15) FireYaz(tarih.AddHours(18));
            if (tarih.DayOfWeek == DayOfWeek.Friday) TahsilatlariAl(tarih);
        }
        isBirimi.Kaydet();

        // ---- Bir günün adımları (yerel fonksiyonlar yukarıdaki değişkenleri kullanır) ----

        // Kritik stoğun altına inen ürüne sabah mal gelir.
        void MalGetir(UrunTarifi u, int gun, DateTime saat, decimal donem)
        {
            decimal? az = gun >= 290 ? u.AzSiparis : null;
            if (stok[u] >= (az is null ? u.Urun.KritikStok : u.Urun.KritikStok / 4)) return;

            decimal miktar = az ?? u.Siparis, maliyet = Yuvarla(u.Maliyet * donem, 1);
            u.Urun.MaliyetiGuncelle(stok[u], miktar, maliyet);
            isBirimi.Repository<StokHareketi>().Ekle(new MalGirisi(u.Urun, miktar, maliyet, KullaniciAdi, "Tedarikçiden alım", saat));
            stok[u] += miktar;
        }

        // Her iş için gelen müşteri sayısı = ortalama × mevsim × haftanın günü; saat sırasıyla.
        List<(IsTarifi Is, DateTime Saat)> GununMusterileri(DateTime tarih)
        {
            var gelenler = new List<(IsTarifi Is, DateTime Saat)>();
            foreach (var isi in isler)
            {
                double mevsim = 1 + isi.YazEtkisi * Math.Cos(2 * Math.PI * (tarih.DayOfYear - 200) / 365); // zirve: temmuz ortası
                double hafta = tarih.DayOfWeek switch { DayOfWeek.Monday => 1.4, DayOfWeek.Saturday => 0.7, _ => 1.0 };
                int sayi = (int)(isi.GunlukMusteri * mevsim * hafta + rastgele.NextDouble());
                for (int i = 0; i < sayi; i++) gelenler.Add((isi, tarih.AddHours(8.5 + rastgele.NextDouble() * 9)));
            }
            return gelenler.OrderBy(g => g.Saat).ToList();
        }

        bool SatisYap(IsTarifi isi, DateTime saat, string fisNo)
        {
            var sepet = isi.Sepet(rastgele).Where(s => stok[s.Urun] >= s.Miktar).ToList(); // elde olmayan ürün satılmaz
            if (sepet.Count == 0) return false;

            // Yarısı kayıtlı müşteri, yarısı kapıdan gelen peşin müşteri. Seramik ustası seramik işine, boyacı boya işine gelir.
            // Sık gelen müşteri listede sıklığı kadar tekrar eder, böylece seçilme ihtimali artar.
            var uygunlar = musteriler.Where(m => m.Alan == isi.Alan || m.Alan == Alan.Genel)
                                     .SelectMany(m => Enumerable.Repeat(m, m.Siklik)).ToList();
            MusteriTarifi? alici = rastgele.NextDouble() < 0.5 ? uygunlar[rastgele.Next(uygunlar.Count)] : null;
            decimal tutar = sepet.Sum(s => s.Miktar * s.Urun.Urun.SatisFiyati);
            bool veresiye = alici is { Musteri.VeresiyeIzni: true } && rastgele.NextDouble() < 0.7
                            && borc[alici] + tutar <= alici.Musteri.RiskLimiti;
            var odeme = veresiye ? OdemeTuru.Veresiye : rastgele.NextDouble() < 0.4 ? OdemeTuru.Nakit : OdemeTuru.Kart;

            var satis = new Satis(fisNo, odeme, KullaniciAdi, alici?.Musteri, saat);
            foreach (var (u, miktar) in sepet)
            {
                satis.SatirEkle(u.Urun, miktar, u.Urun.AnaBirim);
                isBirimi.Repository<StokHareketi>().Ekle(new SatisCikisi(satis, u.Urun, miktar, KullaniciAdi));
                stok[u] -= miktar;
            }
            isBirimi.Repository<Satis>().Ekle(satis);
            if (!veresiye) return true;

            borc[alici!] += satis.ToplamTutar;
            isBirimi.Repository<CariHareket>().Ekle(CariHareket.SatisBorcu(satis, alici!.Musteri, KullaniciAdi));
            return true;
        }

        // Borçluların bir kısmı cuma günü öder; yuvarlak tutar verir, az kaldıysa hesabı kapatır.
        void TahsilatlariAl(DateTime tarih)
        {
            foreach (var m in musteriler.Where(m => borc[m] > 0))
            {
                DateTime saat = tarih.AddHours(15 + rastgele.NextDouble() * 3);
                if (rastgele.NextDouble() > 0.4 || saat > son) continue;
                decimal odenen = Math.Floor(borc[m] * (decimal)(0.4 + rastgele.NextDouble() * 0.6) / 500) * 500;
                if (borc[m] < 5000) odenen = borc[m];
                borc[m] -= odenen;
                string aciklama = m.Alan == Alan.Genel ? "Havale" : "Elden ödeme";
                isBirimi.Repository<CariHareket>().Ekle(CariHareket.Tahsilat(m.Musteri, odenen, KullaniciAdi, aciklama, saat));
            }
        }

        // Ayda bir küçük bir fire: seramik kırılır, torba yırtılır.
        void FireYaz(DateTime saat)
        {
            UrunTarifi u = urunler[rastgele.Next(urunler.Count)];
            if (stok[u] < 1 || saat > son) return;
            string neden = u.Urun is SeramikUrun ? "Kırık kutu" : u.Urun.AnaBirim == "torba" ? "Torba yırtıldı" : "Taşırken hasar gördü";
            isBirimi.Repository<StokHareketi>().Ekle(new FireCikisi(u.Urun, 1, KullaniciAdi, neden, saat));
            stok[u] -= 1;
        }
    }

    private static List<UrunTarifi> UrunleriEkle(IIsBirimi isBirimi)
    {
        var mevcutlar = isBirimi.Repository<Kategori>().Sorgu().ToList();

        // Kullanıcı aynı kategoriyi önceden açtıysa ikincisini oluşturma, onu kullan.
        Kategori BulVeyaEkle(string ad)
        {
            string aranan = TurkceMetin.Sadelestir(ad);
            if (mevcutlar.Find(m => m.Aktif && TurkceMetin.Sadelestir(m.Ad) == aranan) is { } mevcut) return mevcut;
            var yeni = new Kategori(ad);
            isBirimi.Repository<Kategori>().Ekle(yeni);
            return yeni;
        }
        List<Kategori> kategoriler = Kategori.Hazirlar.Select(BulVeyaEkle).ToList();
        isBirimi.AraKaydet(); // ürünler kategori Id'sine ihtiyaç duyar

        List<UrunTarifi> liste = OrnekKatalog.Urunler(kategoriler.Select(k => k.Id).ToList());
        var kayitliAdlar = isBirimi.Repository<Urun>().Sorgu().Select(u => u.Ad).ToHashSet();
        foreach (var t in liste)
        {
            if (kayitliAdlar.Contains(t.Urun.Ad)) throw new IsKuraliHatasi($"\"{t.Urun.Ad}\" ürünü zaten var, örnek veri yüklenmedi.");
            isBirimi.Repository<Urun>().Ekle(t.Urun);
        }
        return liste;
    }

    /// <summary>Pazar günleri ve tarihi her yıl aynı olan resmî tatillerde dükkân kapalıdır.</summary>
    private static bool Kapali(DateTime gun)
        => gun.DayOfWeek == DayOfWeek.Sunday
           || (gun.Month, gun.Day) is (1, 1) or (4, 23) or (5, 1) or (5, 19) or (7, 15) or (8, 30) or (10, 29);

    /// <summary>Tutarı verilen katına yuvarlar: 483,6 ₺ → 485 ₺.</summary>
    private static decimal Yuvarla(decimal tutar, decimal kat) => Math.Round(tutar / kat, MidpointRounding.AwayFromZero) * kat;
}
