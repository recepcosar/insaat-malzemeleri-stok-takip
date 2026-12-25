using YapiStok.Business.Servisler;
using YapiStok.Core.Arayuzler;
using YapiStok.Core.Varliklar;

namespace YapiStok.Business.YapayZeka;

/// <summary>Bir motorun geri test karnesi: saklanan 30 günde toplam satışı ne kadar tutturdu?</summary>
public record GeriTest(string Motor, decimal Tahmin, decimal Gerceklesen)
{
    public decimal Sapma => Math.Abs(Tahmin - Gerceklesen);
    public decimal? SapmaYuzdesi => Gerceklesen == 0 ? null : Math.Round(Sapma / Gerceklesen * 100, 1);
}

public record SiparisOnerisi(int UrunId, string Urun, string Birim, decimal Stok, decimal KritikStok, decimal BeklenenSatis,
                             decimal OnerilenSiparis, int? KacGunYeter, string Yontem);

public record UrunTahmini(SiparisOnerisi Oneri, IReadOnlyList<GunlukMiktar> Gecmis, IReadOnlyList<GunlukMiktar> Gelecek,
                          IReadOnlyList<GeriTest> GeriTestler);

public record GunlukMiktar(DateTime Gun, decimal Miktar, decimal Alt, decimal Ust);

/// <summary>
/// Geçmiş satışlardan önümüzdeki 30 günü tahmin eder ve sipariş önerir.
/// Motorları arayüz üzerinden alır; yeni bir motor eklemek için bu sınıfı değiştirmek gerekmez.
/// </summary>
public class TahminServisi(IIsBirimiFabrikasi fabrika, Oturum oturum, IReadOnlyList<ITahminMotoru> motorlar)
    : TemelServis(fabrika, oturum)
{
    public const int TahminGunu = 30;
    private const int GecmisGunu = 365;

    /// <summary>Bütün ürünler için sipariş önerisi.</summary>
    public List<SiparisOnerisi> Oneriler()
    {
        List<int> urunler;
        using (var isBirimi = Fabrika.Oku())
            urunler = isBirimi.Repository<Urun>().Sorgu().Where(u => u.Aktif).Select(u => u.Id).ToList();

        return urunler.Select(id => Hesapla(id).Oneri).OrderByDescending(o => o.OnerilenSiparis > 0)
                      .ThenBy(o => o.KacGunYeter ?? int.MaxValue).ToList();
    }

    public UrunTahmini Hesapla(int urunId)
    {
        Oturum.YetkiIste(k => k.Yonetebilir || k.StokIsleyebilir, "sipariş önerisi");
        using var isBirimi = Fabrika.Oku();
        var urun = isBirimi.Repository<Urun>().Getir(urunId);
        decimal stok = EldekiStok(isBirimi, urunId);

        DateTime bugun = DateTime.Today;
        List<float> seri = GunlukSeri(isBirimi, urunId, bugun);

        List<GeriTest> karne = GeriTestYap(seri);
        ITahminMotoru motor = EnIyiMotor(seri, karne);
        TahminSonucu tahmin = motor.TahminEt(seri, TahminGunu);

        // Öneri = beklenen satış + elde kalması istenen kritik stok − eldeki stok (yukarı, tam sayıya)
        decimal beklenen = Math.Round(tahmin.Toplam, 1);
        decimal oneri = Math.Max(0, Math.Ceiling(beklenen + urun.KritikStok - stok));

        var ozet = new SiparisOnerisi(urun.Id, urun.Ad, urun.AnaBirim, stok, urun.KritikStok, beklenen, oneri,
                                      KacGunYeter(stok, tahmin), motor.Ad);

        var gecmis = seri.Select((m, i) => new GunlukMiktar(bugun.AddDays(i - seri.Count), (decimal)m, (decimal)m, (decimal)m)).ToList();
        var gelecek = tahmin.Beklenen.Select((m, i) => new GunlukMiktar(bugun.AddDays(i), (decimal)m,
                                             (decimal)tahmin.AltSinir[i], (decimal)tahmin.UstSinir[i])).ToList();
        return new UrunTahmini(ozet, gecmis, gelecek, karne);
    }

    /// <summary>
    /// GERİ TEST: son 30 gün motorlardan saklanır, "bu 30 günü tahmin et" denir ve gerçekle karşılaştırılır.
    /// Modelin başarısını görmediği veriyle ölçeriz; gördüğü veriyle ölçmek ezber sormak olurdu.
    /// </summary>
    private List<GeriTest> GeriTestYap(List<float> seri)
    {
        var egitim = seri.SkipLast(TahminGunu).ToList();
        var sonuclar = new List<GeriTest>();
        if (egitim.Count < TahminGunu) return sonuclar;

        decimal gerceklesen = Math.Round((decimal)seri.TakeLast(TahminGunu).Sum(), 1);
        foreach (var motor in motorlar.Where(m => egitim.Count >= m.EnAzGun))
            sonuclar.Add(new GeriTest(motor.Ad, Math.Round(motor.TahminEt(egitim, TahminGunu).Toplam, 1), gerceklesen));
        return sonuclar;
    }

    /// <summary>Geri testte en az sapan motor seçilir. Yeterli geçmiş yoksa çalışabilen en basit motor.</summary>
    private ITahminMotoru EnIyiMotor(List<float> seri, List<GeriTest> karne)
    {
        string? kazanan = karne.OrderBy(k => k.Sapma).FirstOrDefault()?.Motor;
        return motorlar.FirstOrDefault(m => m.Ad == kazanan)
               ?? motorlar.OrderBy(m => m.EnAzGun).First();
    }

    /// <summary>İlk satıştan düne kadar gün gün satılan miktar. Satış olmayan gün 0 sayılır.</summary>
    private static List<float> GunlukSeri(IIsBirimi isBirimi, int urunId, DateTime bugun)
    {
        DateTime enEski = bugun.AddDays(-GecmisGunu);
        // Repository<SatisCikisi>: kalıtım sayesinde yalnızca satış çıkışları gelir; mal girişi, fire ve sayım karışmaz.
        var gunluk = isBirimi.Repository<SatisCikisi>().Sorgu()
            .Where(h => h.UrunId == urunId && h.Satis!.Durum == SatisDurumu.Tamamlandi && h.Tarih >= enEski && h.Tarih < bugun)
            .Select(h => new { h.Tarih, Miktar = -h.Etki }) // çıkış eksi yazıldığı için işareti çevrilir
            .AsEnumerable()
            .GroupBy(x => x.Tarih.Date)
            .ToDictionary(g => g.Key, g => (float)g.Sum(x => x.Miktar));

        if (gunluk.Count == 0) return [];
        DateTime ilk = gunluk.Keys.Min();
        return Enumerable.Range(0, (bugun - ilk).Days).Select(i => gunluk.GetValueOrDefault(ilk.AddDays(i))).ToList();
    }

    private static int? KacGunYeter(decimal stok, TahminSonucu tahmin)
    {
        if (stok <= 0) return 0; // satış geçmişi olmasa da biten ürün "yeter" görünmesin
        decimal kalan = stok;
        for (int gun = 0; gun < tahmin.Beklenen.Count; gun++)
        {
            kalan -= (decimal)tahmin.Beklenen[gun];
            if (kalan < 0) return gun;
        }
        return null; // 30 günden uzun yeter
    }
}
