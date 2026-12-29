using YapiStok.Business.Modeller;
using YapiStok.Business.YapayZeka;
using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;

namespace YapiStok.Tests;

public class TahminTestleri
{
    [Fact(DisplayName = "ML.NET haftalık düzeni öğrenir, basit ortalama öğrenemez")]
    public void Haftalik_duzen()
    {
        // Pazar 0, pazartesi 40, diğer günler 20
        float Satis(int gun) => (gun % 7) switch { 0 => 0, 1 => 40, _ => 20 };
        var gecmis = Enumerable.Range(0, 210).Select(Satis).ToList();
        var gercek = Enumerable.Range(210, 30).Select(Satis).ToList();

        float Hata(IReadOnlyList<float> tahmin) => tahmin.Zip(gercek, (t, g) => Math.Abs(t - g)).Average();
        float ml = Hata(new MlNetTahminMotoru().TahminEt(gecmis, 30).Beklenen);
        float ort = Hata(new OrtalamaTahminMotoru().TahminEt(gecmis, 30).Beklenen);
        Assert.True(ml < 2, $"ML.NET hatası {ml}");
        Assert.True(ml < ort / 3, $"ML.NET {ml}, ortalama {ort}");
    }

    [Fact(DisplayName = "Senaryo 10: Örnek veri tutarlı, öneriler geri testten geçiyor")]
    public void Ornek_veri_ve_oneriler()
    {
        using var o = new TestOrtami();
        o.OrnekVeri.Yukle();

        var urunler = o.Urunler.Listele();
        Assert.Equal(12, urunler.Count);
        Assert.All(urunler, u => Assert.True(u.Stok >= 0, $"{u.Ad} stoğu eksi: {u.Stok}"));
        Assert.Contains(urunler, u => u.Kritik);
        Assert.All(o.Musteriler.Listele(), m => Assert.InRange(m.Bakiye, 0, m.RiskLimiti));

        var tahmin = o.Tahmin.Hesapla(urunler.First(u => u.Ad.StartsWith("Seramik Yapıştırıcısı Gri")).Id);
        Assert.Equal(2, tahmin.GeriTestler.Count);
        Assert.Equal(tahmin.GeriTestler.MinBy(g => g.Sapma)!.Motor, tahmin.Oneri.Yontem);
        Assert.Equal(30, tahmin.Gelecek.Count);
        Assert.All(o.Tahmin.Oneriler(), x => Assert.True(x.OnerilenSiparis >= 0));
        var ozet = o.Ozet.Hazirla();
        Assert.Equal(ozet.Son30Gun.Sum(g => g.Tutar), ozet.KategoriSatislari.Sum(k => k.Tutar)); // iki grafik aynı toplamı gösterir
    }

    [Fact(DisplayName = "Stoğu biten ürün 0 gün yeter")]
    public void Biten_urun_sifir_gun_yeter()
    {
        using var o = new TestOrtami();
        Assert.Equal(0, o.Tahmin.Hesapla(o.Cimento(stok: 0)).Oneri.KacGunYeter);
    }

    [Fact(DisplayName = "Kategori önceden açılmışsa örnek veri ikincisini oluşturmaz")]
    public void Ornek_veri_mevcut_kategoriyi_kullanir()
    {
        using var o = new TestOrtami();
        int id = o.Urunler.KategoriEkle("SERAMİK");
        o.OrnekVeri.Yukle();

        Assert.Equal(5, o.Urunler.Kategoriler().Count);
        var seramik = o.Urunler.Listele().First(u => u.Ad.StartsWith("Yer Seramiği"));
        Assert.Equal(id, o.Urunler.Getir(seramik.Id).KategoriId);
    }

    [Fact(DisplayName = "Örnek veri kendi ürün ve satışına dokunmadan, yalnızca bir kez yüklenir")]
    public void Ornek_veri_bir_kez_yuklenir()
    {
        using var o = new TestOrtami();
        int id = o.Cimento(stok: 12);
        int satis = o.Satislar.SatisYap(OdemeTuru.Nakit, null, [new SepetSatiri(id, 2, "torba")]);
        Assert.True(o.OrnekVeri.Yuklenebilir());
        o.OrnekVeri.Yukle();

        Assert.Equal(13, o.Urunler.Listele().Count);
        Assert.Equal(10, o.Stok.GuncelStok(id)); // kullanıcının ürününe ve satışına dokunulmadı
        Assert.Equal(570m, o.Satislar.Getir(satis).ToplamTutar);
        Assert.False(o.OrnekVeri.Yuklenebilir());
        Assert.Throws<IsKuraliHatasi>(() => o.OrnekVeri.Yukle());
    }

    [Theory(DisplayName = "Örnek veri hangi gün yüklenirse yüklensin sunuma uygun")]
    [InlineData("2026-12-26")]
    [InlineData("2026-12-27")]
    [InlineData("2026-12-28")]
    [InlineData("2026-12-29")]
    [InlineData("2026-12-30")]
    [InlineData("2027-01-04")]
    public void Ornek_veri_her_gun_uygun(string gun)
    {
        using var o = new TestOrtami();
        DateTime simdi = DateTime.Parse(gun).AddHours(14);
        o.OrnekVeri.Yukle(simdi: simdi);
        var satislar = o.Satislar.Listele(simdi.AddYears(-2), simdi.AddYears(1));
        Assert.All(satislar, s => Assert.True(s.Tarih <= simdi && s.Tarih.DayOfWeek != DayOfWeek.Sunday)); // gelecekte ve pazar günü satış yok
        Assert.True(satislar[0].Tarih >= simdi.AddDays(-3)); // veri güncel
        var urunler = o.Urunler.Listele();

        Assert.All(urunler, u => Assert.True(u.Stok >= 0));
        Assert.InRange(urunler.Count(u => u.Kritik), 1, 5);
        // Sunumdaki satış: Kuzeytepe İnşaat'a veresiye 1 palet yapıştırıcı ve 20 m² seramik
        int Id(string ad) => urunler.Single(u => u.Ad.StartsWith(ad)).Id;
        int musteri = o.Musteriler.Listele().Single(m => m.Ad.StartsWith("Kuzeytepe")).Id;
        int satis = o.Satislar.SatisYap(OdemeTuru.Veresiye, musteri, [new(Id("Seramik Yapıştırıcısı Gri"), 1, "palet"), new(Id("Yer Seramiği"), 20, "m²")]);
        Assert.Equal(27_930m, o.Satislar.Getir(satis).ToplamTutar);
    }

    [Fact(DisplayName = "Hiç satışı olmayan üründe program çökmez")]
    public void Gecmisi_olmayan_urun()
    {
        using var o = new TestOrtami(Rol.Patron);
        var t = o.Tahmin.Hesapla(o.Cimento(10));
        Assert.Equal((0m, 40m), (t.Oneri.BeklenenSatis, t.Oneri.OnerilenSiparis)); // kritik stok 50 − eldeki 10
    }
}
