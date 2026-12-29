using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.Tests;

public class UrunTestleri
{
    [Fact(DisplayName = "Senaryo 1: 20 ton Ø12 demir = 20.000 kg = 1.875 boy")]
    public void Demir_formulden_cevrilir()
    {
        var demir = new DemirUrun("Ø12", 1, 34, 0, capMm: 12);
        decimal kg = demir.AnaBirimeCevir(20, "ton");
        Assert.Equal(20_000m, kg);
        Assert.Equal(20m, demir.AnaBirimdenCevir(kg, "ton"));
        Assert.Equal(1_875m, demir.AnaBirimdenCevir(kg, "boy"));
    }

    [Theory(DisplayName = "Senaryo 2: Seramik metrekaresi tam kutuya yuvarlanır")]
    [InlineData(20, 14)]     // 13,89 → 14
    [InlineData(14.4, 10)]   // tam 10 kutu
    [InlineData(1, 1)]
    public void Seramik_tam_kutuya_yuvarlanir(decimal metrekare, decimal beklenenKutu)
        => Assert.Equal(beklenenKutu, new SeramikUrun("Seramik", 1, 600, 0, 1.44m).AnaBirimeCevir(metrekare, "m²"));

    [Fact(DisplayName = "Çok biçimlilik: aynı çağrı, her üründe farklı hesap")]
    public void Ayni_cagri_farkli_sonuc()
    {
        List<(Urun Urun, string Birim, decimal Beklenen)> urunler =
        [
            (new PaketliUrun("Çimento", 1, 1, 0, "torba", "palet", 40), "palet", 80m),
            (new DemirUrun("Ø12", 1, 1, 0, 12), "boy", 21.333m),
            (new SeramikUrun("Seramik", 1, 1, 0, 1.44m), "m²", 2m)
        ];
        foreach (var (urun, birim, beklenen) in urunler)
            Assert.Equal(beklenen, urun.AnaBirimeCevir(2, birim));
    }

    [Fact(DisplayName = "Çimento yarım satılmaz, kum küsuratlı satılır")]
    public void Yarim_birim()
    {
        var cimento = new PaketliUrun("Çimento", 1, 285, 0, "torba", "palet", 40);
        Assert.Throws<DogrulamaHatasi>(() => cimento.AnaBirimeCevir(1.5m, "torba"));
        Assert.Equal(20m, cimento.AnaBirimeCevir(0.5m, "palet")); // yarım palet = 20 tam torba

        var kum = new PaketliUrun("Kum", 1, 780, 0, "m³", "kamyon", 14, bolunebilir: true);
        Assert.Equal(1.5m, kum.AnaBirimeCevir(1.5m, "m³"));
    }

    [Fact(DisplayName = "Ağırlıklı ortalama maliyet: 100×200 + 300×240 → 230")]
    public void Agirlikli_ortalama_maliyet()
    {
        var urun = new PaketliUrun("Çimento", 1, 285, 0, "torba", "palet", 40);
        urun.MaliyetiGuncelle(0, 100, 200);
        urun.MaliyetiGuncelle(100, 300, 240);
        Assert.Equal(230m, urun.OrtalamaMaliyet);
    }

    [Fact(DisplayName = "Hatalı girişler kabul edilmez")]
    public void Dogrulama()
    {
        Assert.Throws<DogrulamaHatasi>(() => new PaketliUrun("  ", 1, 1, 0, "torba", "palet", 40));
        Assert.Throws<DogrulamaHatasi>(() => new PaketliUrun("Çimento", 1, -5, 0, "torba", "palet", 40));
        Assert.Throws<DogrulamaHatasi>(() => new PaketliUrun("Çimento", 1, 0, 0, "torba", "palet", 40)); // fiyat unutulmuş
        Assert.Throws<DogrulamaHatasi>(() => new Musteri("Ali", "abc"));
        Assert.Equal("0500 000 00 01", new Musteri("Ali", " 0500 000 00 01 ").Telefon);
        Assert.Null(new Musteri("Ali", "").Telefon); // telefon zorunlu değil
        Assert.Throws<DogrulamaHatasi>(() => new PaketliUrun("Çimento", 1, 5, 0, "torba", "torba", 40));
        Assert.Throws<DogrulamaHatasi>(() => new DemirUrun("Ø12", 1, 1, 0, 12).AnaBirimeCevir(1, "torba"));
        Assert.Throws<DogrulamaHatasi>(() => new Kullanici("ali", "Ali", Rol.Depocu, "123"));
    }

    [Theory(DisplayName = "Arama Türkçe karaktere takılmaz")]
    [InlineData("Çimento", "cimento")]
    [InlineData("IŞIK İĞNE", "isik igne")]
    [InlineData("ığüşöç", "igusoc")]
    public void Turkce_sadelestirme(string metin, string beklenen) => Assert.Equal(beklenen, TurkceMetin.Sadelestir(metin));

    [Theory(DisplayName = "Aramada kelimelerin sırası önemli değil, hepsi geçmeli")]
    [InlineData("gri yapistirici", true)]
    [InlineData("Yapıştırıcısı  GRİ", true)]
    [InlineData("", true)]
    [InlineData("beyaz yapistirici", false)]
    public void Kelime_kelime_arama(string aranan, bool beklenen)
        => Assert.Equal(beklenen, TurkceMetin.Eslesiyor(TurkceMetin.Sadelestir("Seramik Yapıştırıcısı Gri 25 kg"), aranan));

    [Fact(DisplayName = "Şifre açık halde saklanmaz, doğru şifre tanınır")]
    public void Sifre_ozetlenir()
    {
        var k1 = new Kullanici("a", "A", Rol.Patron, "deneme-sifre");
        var k2 = new Kullanici("b", "B", Rol.Patron, "deneme-sifre");
        Assert.DoesNotContain("deneme", k1.SifreOzeti);
        Assert.NotEqual(k1.SifreOzeti, k2.SifreOzeti); // tuz sayesinde aynı şifrenin özeti bile farklı
        Assert.True(k1.SifreDogruMu("deneme-sifre"));
        Assert.False(k1.SifreDogruMu("Deneme-sifre"));
    }
}
