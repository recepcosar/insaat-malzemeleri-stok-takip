using YapiStok.Core.Arayuzler;
using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.Business.Servisler;

/// <summary>
/// Sunum için UYDURMA bir yıllık veri üretir. Gerçek dükkân verisi değildir;
/// fiş numaraları "ORNEK-" ile başlar ve ana ekranda uyarı görünür.
/// </summary>
public class OrnekVeriServisi(IIsBirimiFabrikasi fabrika, Oturum oturum) : TemelServis(fabrika, oturum)
{
    public const string FisOnEki = "ORNEK-";
    private const string Yapan = "örnek";

    /// <summary>Ürün, günlük ortalama satış, alış maliyeti ve yazın satışın ne kadar arttığı.
    /// SonAylardaAzMal: kritik stok uyarısı görülebilsin diye bu ürünlere azar azar mal gelir.</summary>
    private record UrunTarifi(Urun Urun, double GunlukTalep, decimal Maliyet, double YazEtkisi, bool SonAylardaAzMal = false);

    /// <summary>Örnek veri bir kez yüklenir. Kullanıcının kendi satışları engel değildir: örnek fişler "ORNEK-" ile ayrılır.</summary>
    public bool Yuklenebilir()
    {
        using var isBirimi = Fabrika.Oku();
        return !Yuklenmis(isBirimi);
    }

    private static bool Yuklenmis(IIsBirimi isBirimi)
        => isBirimi.Repository<Satis>().Sorgu().Any(s => s.FisNo.StartsWith(FisOnEki));

    /// <param name="tohum">Aynı tohum, aynı gün için hep aynı veriyi üretir.</param>
    /// <param name="bugun">Verinin bittiği gün; boşsa bugün.</param>
    public void Yukle(int tohum = 2026, DateTime? bugun = null)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "örnek veri yükleme");
        using var isBirimi = Fabrika.Yaz();
        if (Yuklenmis(isBirimi)) throw new IsKuraliHatasi("Örnek veri zaten yüklenmiş.");

        var rastgele = new Random(tohum);
        List<UrunTarifi> tarifler = UrunleriEkle(isBirimi);
        List<Musteri> musteriler = MusterileriEkle(isBirimi);
        var stok = new Dictionary<Urun, decimal>();

        DateTime sonGun = (bugun ?? DateTime.Today).Date;
        DateTime ilkGun = sonGun.AddDays(-365);
        foreach (var t in tarifler) MalGetir(isBirimi, t, ilkGun, stok);

        var borclar = musteriler.ToDictionary(m => m, _ => 0m);
        int fis = 0;
        for (int gun = 0; gun < 365; gun++)
        {
            DateTime tarih = ilkGun.AddDays(gun);
            if (tarih.DayOfWeek == DayOfWeek.Sunday) continue; // pazar kapalı

            foreach (var t in tarifler)
            {
                decimal miktar = GunlukMiktar(t, tarih, rastgele);
                if (miktar <= 0) continue;
                bool azMal = t.SonAylardaAzMal && gun >= 290;
                decimal altSinir = azMal ? 0 : t.Urun.KritikStok;
                if (stok[t.Urun] < miktar + altSinir) MalGetir(isBirimi, t, tarih, stok, azMal);
                if (stok[t.Urun] < miktar) continue;

                Musteri? musteri = rastgele.NextDouble() < 0.35 ? musteriler[rastgele.Next(musteriler.Count)] : null;
                decimal tutar = miktar * t.Urun.SatisFiyati;
                bool veresiye = musteri is { VeresiyeIzni: true } && borclar[musteri] + tutar <= musteri.RiskLimiti;
                var odeme = veresiye ? OdemeTuru.Veresiye : rastgele.NextDouble() < 0.5 ? OdemeTuru.Nakit : OdemeTuru.Kart;

                var satis = new Satis($"{FisOnEki}{++fis:00000}", odeme, Yapan, musteri, tarih.AddHours(8 + rastgele.NextDouble() * 10));
                var satir = satis.SatirEkle(t.Urun, miktar, t.Urun.AnaBirim);
                stok[t.Urun] -= satir.AnaMiktar;
                isBirimi.Repository<Satis>().Ekle(satis);
                isBirimi.Repository<StokHareketi>().Ekle(new SatisCikisi(satis, t.Urun, satir.AnaMiktar, Yapan));
                if (veresiye)
                {
                    borclar[musteri!] += satis.ToplamTutar;
                    isBirimi.Repository<CariHareket>().Ekle(CariHareket.SatisBorcu(satis, musteri!, Yapan));
                }
            }

            foreach (var m in musteriler.Where(m => borclar[m] > 0 && rastgele.NextDouble() < 0.03))
            {
                decimal odenen = Math.Round(borclar[m] * (decimal)(0.4 + rastgele.NextDouble() * 0.5), 2, MidpointRounding.AwayFromZero);
                borclar[m] -= odenen;
                isBirimi.Repository<CariHareket>().Ekle(CariHareket.Tahsilat(m, odenen, Yapan, "Elden ödeme", tarih.AddHours(17)));
            }
        }

        if (stok[tarifler[0].Urun] >= 2)
            isBirimi.Repository<StokHareketi>().Ekle(new FireCikisi(tarifler[0].Urun, 2, Yapan, "Kırık kutu", sonGun.AddDays(-4)));
        isBirimi.Kaydet();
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
        List<Kategori> k = Kategori.Hazirlar.Select(BulVeyaEkle).ToList();
        isBirimi.AraKaydet(); // ürünler kategori Id'sine ihtiyaç duyar
        int seramik = k[0].Id, pvc = k[1].Id, boya = k[2].Id, kalekim = k[3].Id, derz = k[4].Id;

        List<UrunTarifi> liste =
        [
            new(new SeramikUrun("Yer Seramiği Gri 60x60", seramik, 620m, 25, 1.44m), 7, 430m, 0.25),
            new(new SeramikUrun("Duvar Seramiği Beyaz 30x60", seramik, 510m, 25, 1.62m), 6, 350m, 0.25),
            new(new SeramikUrun("Granit Seramik Krem 60x120", seramik, 980m, 15, 1.44m), 4, 690m, 0.3),
            new(new PaketliUrun("PVC Süpürgelik Beyaz 2,5 m", pvc, 95m, 60, "boy", "paket", 10), 22, 62m, 0.3),
            new(new PaketliUrun("PVC Lambri Beyaz 3 m", pvc, 160m, 40, "boy", "paket", 8), 14, 108m, 0.2),
            new(new PaketliUrun("PVC Boru Ø50 3 m", pvc, 135m, 30, "boy", "paket", 10), 10, 90m, 0.35, SonAylardaAzMal: true),
            new(new PaketliUrun("İç Cephe Boyası Beyaz 15 L", boya, 1850m, 15, "kova", "koli", 2), 3, 1290m, 0.3, SonAylardaAzMal: true),
            new(new PaketliUrun("Dış Cephe Boyası Beyaz 15 L", boya, 2350m, 10, "kova", "koli", 2), 2.5, 1650m, 0.7),
            new(new PaketliUrun("Seramik Yapıştırıcısı Gri 25 kg", kalekim, 165m, 120, "torba", "palet", 50), 34, 110m, 0.45),
            new(new PaketliUrun("Seramik Yapıştırıcısı Beyaz 25 kg", kalekim, 210m, 40, "torba", "palet", 50), 8, 142m, 0.35, SonAylardaAzMal: true),
            new(new PaketliUrun("Derz Dolgu Beyaz 5 kg", derz, 120m, 30, "torba", "koli", 4), 9, 78m, 0.3),
            new(new PaketliUrun("Derz Dolgu Gri 5 kg", derz, 125m, 25, "torba", "koli", 4), 7, 82m, 0.3)
        ];
        var kayitliAdlar = isBirimi.Repository<Urun>().Sorgu().Select(u => u.Ad).ToHashSet();
        foreach (var t in liste)
        {
            if (kayitliAdlar.Contains(t.Urun.Ad)) throw new IsKuraliHatasi($"\"{t.Urun.Ad}\" ürünü zaten var, örnek veri yüklenmedi.");
            isBirimi.Repository<Urun>().Ekle(t.Urun);
        }
        return liste;
    }

    private static List<Musteri> MusterileriEkle(IIsBirimi isBirimi)
    {
        // Uydurma adlar: gerçek kişi ya da firma değildir.
        List<Musteri> liste =
        [
            new("Örnek İnşaat Ltd.", "0500 000 00 01", true, 400_000),
            new("Deneme Yapı Kooperatifi", "0500 000 00 02", true, 250_000),
            new("Usta Ahmet (örnek)", "0500 000 00 03", true, 60_000),
            new("Usta Çiğdem (örnek)", "0500 000 00 04", true, 40_000),
            new("Şükrü Tadilat (örnek)", "0500 000 00 05")
        ];
        foreach (var m in liste) isBirimi.Repository<Musteri>().Ekle(m);
        return liste;
    }

    /// <summary>Normalde yaklaşık bir aylık, azMal ise dört günlük mal getirir.</summary>
    private static void MalGetir(IIsBirimi isBirimi, UrunTarifi t, DateTime tarih, Dictionary<Urun, decimal> stok, bool azMal = false)
    {
        decimal miktar = Math.Ceiling((decimal)t.GunlukTalep * (azMal ? 4 : 32) + (azMal ? 0 : t.Urun.KritikStok));
        t.Urun.MaliyetiGuncelle(stok.GetValueOrDefault(t.Urun), miktar, t.Maliyet);
        isBirimi.Repository<StokHareketi>().Ekle(new MalGirisi(t.Urun, miktar, t.Maliyet, Yapan, "Tedarikçiden alım", tarih.AddHours(7)));
        stok[t.Urun] = stok.GetValueOrDefault(t.Urun) + miktar;
    }

    /// <summary>Talep = ortalama × mevsim × haftanın günü × rastgelelik. Bazı günler hiç satış olmaz.</summary>
    private static decimal GunlukMiktar(UrunTarifi t, DateTime gun, Random rastgele)
    {
        if (rastgele.NextDouble() < 0.12) return 0;
        double mevsim = 1 + t.YazEtkisi * Math.Cos(2 * Math.PI * (gun.DayOfYear - 200) / 365); // zirve: temmuz ortası
        double hafta = gun.DayOfWeek switch { DayOfWeek.Monday => 1.35, DayOfWeek.Saturday => 0.7, _ => 1.0 };
        double gurultu = 0.6 + rastgele.NextDouble() * 0.8;
        return (decimal)Math.Round(t.GunlukTalep * mevsim * hafta * gurultu);
    }
}
