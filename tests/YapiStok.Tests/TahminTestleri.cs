using YapiStok.Business.YapayZeka;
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

        var tahmin = o.Tahmin.Hesapla(urunler.First(u => u.Ad.StartsWith("Portland")).Id);
        Assert.Equal(2, tahmin.GeriTestler.Count);
        Assert.Equal(tahmin.GeriTestler.MinBy(g => g.Sapma)!.Motor, tahmin.Oneri.Yontem);
        Assert.Equal(30, tahmin.Gelecek.Count);
        Assert.All(o.Tahmin.Oneriler(), x => Assert.True(x.OnerilenSiparis >= 0));
        Assert.True(o.Ozet.Hazirla().OrnekVeriVar);
    }

    [Fact(DisplayName = "Hiç satışı olmayan üründe program çökmez")]
    public void Gecmisi_olmayan_urun()
    {
        using var o = new TestOrtami(Rol.Patron);
        var t = o.Tahmin.Hesapla(o.Cimento(10));
        Assert.Equal((0m, 40m), (t.Oneri.BeklenenSatis, t.Oneri.OnerilenSiparis)); // kritik stok 50 − eldeki 10
    }
}
