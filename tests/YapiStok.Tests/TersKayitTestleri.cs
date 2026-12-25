using YapiStok.Business.Modeller;
using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;

namespace YapiStok.Tests;

/// <summary>Yanlış kayıtlar silinmez, ters kayıtla düzeltilir (satış iptali Senaryo 5'te).</summary>
public class TersKayitTestleri
{
    [Fact(DisplayName = "Yanlış mal girişi iptal edilir: kayıt durur, stok ve maliyet düzelir")]
    public void Giris_iptali()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(100);                          // 100 torba × 200 TL
        o.Stok.MalGirisi(cimento, 50, "torba", 5, null);       // yanlış: 200 yerine 5 yazılmış
        Assert.Equal(135m, o.Urunler.Getir(cimento).OrtalamaMaliyet);
        int yanlis = o.Stok.StokKarti(cimento)[^1].Id;

        Assert.Throws<DogrulamaHatasi>(() => o.Stok.GirisIptalEt(yanlis, " "));
        o.Stok.GirisIptalEt(yanlis, "Fiyat yanlış yazıldı");

        Assert.Equal(100m, o.Stok.GuncelStok(cimento));
        Assert.Equal(200m, o.Urunler.Getir(cimento).OrtalamaMaliyet);
        var kart = o.Stok.StokKarti(cimento);
        Assert.Equal([100m, 150m, 100m], kart.Select(s => s.Kalan));
        Assert.Equal([true, false, false], kart.Select(s => s.IptalEdilebilir));
        Assert.Throws<IsKuraliHatasi>(() => o.Stok.GirisIptalEt(yanlis, "ikinci kez"));
        Assert.Throws<IsKuraliHatasi>(() => o.Stok.GirisIptalEt(kart[^1].Id, "iptalin iptali"));
    }

    [Fact(DisplayName = "Satılmış malın girişi iptal edilemez; önce doğru giriş eklenir")]
    public void Satilmis_giris_iptali()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(0);
        o.Stok.MalGirisi(cimento, 100, "torba", 20, "yanlış");
        o.Satislar.SatisYap(OdemeTuru.Nakit, null, [new SepetSatiri(cimento, 10, "torba")]);
        int yanlis = o.Stok.StokKarti(cimento)[0].Id;
        Assert.Throws<IsKuraliHatasi>(() => o.Stok.GirisIptalEt(yanlis, "Fiyat yanlış"));
        Assert.Equal(90m, o.Stok.GuncelStok(cimento));

        o.Stok.MalGirisi(cimento, 100, "torba", 200, "doğrusu");
        o.Stok.GirisIptalEt(yanlis, "Fiyat yanlış");
        Assert.Equal(90m, o.Stok.GuncelStok(cimento));
        Assert.Equal(200m, o.Urunler.Getir(cimento).OrtalamaMaliyet);

        o.RolDegistir(Rol.Depocu);
        Assert.Throws<YetkiHatasi>(() => o.Stok.GirisIptalEt(yanlis, "yetkisiz"));
        Assert.All(o.Stok.StokKarti(cimento), s => Assert.Null(s.BirimMaliyet));
    }

    [Fact(DisplayName = "Tahsilat: borçtan fazla alınamaz, yanlışsa ters kayıtla iptal edilir")]
    public void Tahsilat_iptali()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(100), musteri = o.VeresiyeMusteri();
        o.Satislar.SatisYap(OdemeTuru.Veresiye, musteri, [new SepetSatiri(cimento, 10, "torba")]); // 2.850 TL borç
        Assert.Throws<IsKuraliHatasi>(() => o.Musteriler.TahsilatAl(musteri, 2_850.01m, null));

        o.Musteriler.TahsilatAl(musteri, 1_000, null);
        Assert.Equal((1_850m, 1_000m), (o.Borc(musteri), o.Ozet.Hazirla().BugunkuTahsilat));
        var ekstre = o.Musteriler.Ekstre(musteri);
        Assert.Equal([false, true], ekstre.Select(s => s.IptalEdilebilir));

        o.Musteriler.TahsilatIptalEt(ekstre[1].Id, "Tutar yanlış");
        Assert.Equal((2_850m, 0m), (o.Borc(musteri), o.Ozet.Hazirla().BugunkuTahsilat));
        Assert.Equal(3, o.Musteriler.Ekstre(musteri).Count);
        Assert.Throws<IsKuraliHatasi>(() => o.Musteriler.TahsilatIptalEt(ekstre[1].Id, "ikinci kez"));
        Assert.Throws<IsKuraliHatasi>(() => o.Musteriler.TahsilatIptalEt(ekstre[0].Id, "satış kaydı"));
        o.RolDegistir(Rol.SatisElemani);
        Assert.Throws<YetkiHatasi>(() => o.Musteriler.TahsilatIptalEt(ekstre[1].Id, "yetkisiz"));
    }

    [Fact(DisplayName = "Ortalama maliyet hareketlerden yeniden hesaplanınca aynı çıkar")]
    public void Maliyet_hareketlerden_bulunur()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(100);                                   // 200 TL'den
        o.Satislar.SatisYap(OdemeTuru.Nakit, null, [new SepetSatiri(cimento, 30, "torba")]);
        o.Stok.MalGirisi(cimento, 50, "torba", 243.17m, null);
        int satis = o.Satislar.SatisYap(OdemeTuru.Nakit, null, [new SepetSatiri(cimento, 60, "torba")]);
        o.Stok.MalGirisi(cimento, 5, "palet", 9_100m, null);            // torbası 227,50 TL
        o.Satislar.IptalEt(satis, "Vazgeçti");
        o.Stok.FireKaydet(cimento, 7, "torba", "Yırtık");
        o.Stok.SayimKaydet(cimento, 250, "Rafta eksik");
        o.Stok.MalGirisi(cimento, 40, "torba", 251, null);

        using var isBirimi = o.Fabrika.Oku();
        var urun = isBirimi.Repository<Urun>().Getir(cimento);
        decimal kayitli = urun.OrtalamaMaliyet;
        urun.MaliyetiYenidenHesapla(isBirimi.Repository<StokHareketi>().Sorgu().OrderBy(h => h.Id).ToList());
        Assert.Equal(kayitli, urun.OrtalamaMaliyet);
        Assert.InRange(kayitli, 200.01m, 250.99m);
    }
}
