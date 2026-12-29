using Microsoft.EntityFrameworkCore;
using YapiStok.Business.Modeller;
using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;

namespace YapiStok.Tests;

/// <summary>CLAUDE.md'deki senaryolar, gerçek bir SQLite veritabanı üzerinde.</summary>
public class SenaryoTestleri
{
    [Fact(DisplayName = "Senaryo 3: Veresiye satışta stok azalır, borç artar")]
    public void Veresiye_satis()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(1000), musteri = o.VeresiyeMusteri();
        o.Satislar.SatisYap(OdemeTuru.Veresiye, musteri, [new SepetSatiri(cimento, 10, "palet")]);
        Assert.Equal(600m, o.Stok.GuncelStok(cimento));
        Assert.Equal(114_000m, o.Borc(musteri)); // 400 torba × 285 TL
    }

    [Fact(DisplayName = "Senaryo 4: Stok yetmezse hiçbir şey kaydedilmez")]
    public void Yetersiz_stokta_hepsi_geri_alinir()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(100), musteri = o.VeresiyeMusteri();
        // İlk satır stoğa sığıyor, ikincisi sığmıyor: ilk satır da kaydedilmemeli.
        var hata = Assert.Throws<YetersizStokHatasi>(() => o.Satislar.SatisYap(OdemeTuru.Veresiye, musteri,
            [new SepetSatiri(cimento, 60, "torba"), new SepetSatiri(cimento, 60, "torba")]));
        Assert.Equal(40m, hata.Mevcut);
        Assert.Equal(100m, o.Stok.GuncelStok(cimento));
        Assert.Equal(0m, o.Borc(musteri));
        Assert.Empty(o.Satislar.Listele(DateTime.Today, DateTime.Today));
    }

    [Fact(DisplayName = "Senaryo 5: İptalde fiş durur, stok ve borç ters kayıtla döner")]
    public void Iptal_ters_kayit()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(1000), musteri = o.VeresiyeMusteri();
        int satis = o.Satislar.SatisYap(OdemeTuru.Veresiye, musteri, [new SepetSatiri(cimento, 100, "torba")]);
        o.Satislar.IptalEt(satis, "Müşteri vazgeçti");

        Assert.Equal(1000m, o.Stok.GuncelStok(cimento));
        Assert.Equal(0m, o.Borc(musteri));
        var fis = Assert.Single(o.Satislar.Listele(DateTime.Today, DateTime.Today));
        Assert.Equal(("İptal edildi", "Müşteri vazgeçti", "test"), (fis.Durum, fis.IptalNedeni, fis.IptalEden));
        Assert.Equal(["Satış iptali", "Satış", "Mal girişi"], o.Stok.Hareketler(DateTime.Today, DateTime.Today).Select(h => h.Tur));
        Assert.Equal(2, o.Musteriler.Ekstre(musteri).Count);
        Assert.Throws<IsKuraliHatasi>(() => o.Satislar.IptalEt(satis, "ikinci kez"));
    }

    [Fact(DisplayName = "Senaryo 6: Sayımda eksik çıkan 3 torba nedeniyle kaydedilir")]
    public void Sayim_farki()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(100);
        Assert.Throws<DogrulamaHatasi>(() => o.Stok.SayimKaydet(cimento, 97, " "));
        Assert.Equal(-3m, o.Stok.SayimKaydet(cimento, 97, "Rafta eksik"));
        Assert.Equal(97m, o.Stok.GuncelStok(cimento));
        Assert.Contains(o.Stok.Hareketler(DateTime.Today, DateTime.Today), h => h is { Tur: "Sayım farkı", Miktar: -3, Aciklama: "Rafta eksik" });
    }

    [Fact(DisplayName = "Senaryo 7: Zam eski satışı değiştirmez")]
    public void Zam_gecmisi_bozmaz()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(100);
        int satis = o.Satislar.SatisYap(OdemeTuru.Nakit, null, [new SepetSatiri(cimento, 10, "torba")]);
        o.Urunler.Guncelle(cimento, u => u.SatisFiyati = 307.80m);
        Assert.Equal(2_850m, o.Satislar.Getir(satis).ToplamTutar);
        int yeni = o.Satislar.SatisYap(OdemeTuru.Nakit, null, [new SepetSatiri(cimento, 10, "torba")]);
        Assert.Equal(3_078m, o.Satislar.Getir(yeni).ToplamTutar);
    }

    [Fact(DisplayName = "Ürünün adı değişse de eski fişte eski adı kalır")]
    public void Eski_fiste_eski_ad()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(100);
        int satis = o.Satislar.SatisYap(OdemeTuru.Nakit, null, [new SepetSatiri(cimento, 1, "torba")]);
        o.Urunler.Guncelle(cimento, u => u.Ad = "Portland Çimento");
        Assert.Equal("Çimento", o.Satislar.Getir(satis).Satirlar.Single().UrunAdi);
    }

    [Fact(DisplayName = "Aynı ad büyük/küçük harf farkıyla ikinci kez açılamaz")]
    public void Ayni_ad()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(0);
        Assert.Throws<DogrulamaHatasi>(() => o.Urunler.Ekle(new PaketliUrun("CIMENTO", o.KategoriId(), 1, 0, "torba", "palet", 40)));
        Assert.Throws<DogrulamaHatasi>(() => o.Urunler.KategoriEkle("genel"));
        o.Urunler.Guncelle(cimento, u => u.Ad = "çimento"); // kendi adını düzeltebilir
    }

    [Fact(DisplayName = "Yarım torba satılamaz, alınamaz, sayılamaz")]
    public void Yarim_torba()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(100);
        Assert.Throws<DogrulamaHatasi>(() => o.Satislar.SatisYap(OdemeTuru.Nakit, null, [new SepetSatiri(cimento, 1.5m, "torba")]));
        Assert.Throws<DogrulamaHatasi>(() => o.Stok.MalGirisi(cimento, 1.5m, "torba", 200, null));
        Assert.Throws<DogrulamaHatasi>(() => o.Stok.SayimKaydet(cimento, 97.5m, "Rafta eksik"));
        int seramik = o.Urunler.Ekle(new SeramikUrun("Seramik", o.KategoriId(), 600, 0, 1.44m));
        Assert.Throws<DogrulamaHatasi>(() => o.Stok.SayimKaydet(seramik, 12.3m, "Fazla çıktı"));
        Assert.Equal(100m, o.Stok.GuncelStok(cimento));
        Assert.Equal(-100m, o.Stok.SayimKaydet(cimento, 0, "Raf boş"));
    }

    [Fact(DisplayName = "Toplu zam yalnızca seçilen kategoriyi artırır, eski satışı değiştirmez")]
    public void Toplu_zam()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(100);
        int demirKategorisi = o.Urunler.KategoriEkle("Demir");
        int demir = o.Urunler.Ekle(new DemirUrun("Demir Ø8", demirKategorisi, 34.5m, 0, 8));
        int pasif = o.Urunler.Ekle(new DemirUrun("Eski demir", demirKategorisi, 30m, 0, 10));
        o.Urunler.AktifligiDegistir(pasif);
        int satis = o.Satislar.SatisYap(OdemeTuru.Nakit, null, [new SepetSatiri(cimento, 10, "torba")]);
        decimal Fiyat(int id) => o.Urunler.Getir(id).SatisFiyati;

        Assert.Equal(1, o.Urunler.TopluZam(demirKategorisi, 7.5m));
        Assert.Equal((37.09m, 285m, 30m), (Fiyat(demir), Fiyat(cimento), Fiyat(pasif))); // 37,0875 → 37,09

        Assert.Equal(2, o.Urunler.TopluZam(null, 10));
        Assert.Equal((40.80m, 313.50m), (Fiyat(demir), Fiyat(cimento)));
        Assert.Equal(2_850m, o.Satislar.Getir(satis).ToplamTutar);
    }

    [Fact(DisplayName = "Toplu zam: hatalı oran, boş kategori ve yetkisiz kullanıcı reddedilir")]
    public void Toplu_zam_reddedilir()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(0);
        int bosKategori = o.Urunler.KategoriEkle("Boş");
        foreach (decimal oran in new[] { 0m, -10m, 201m })
            Assert.Throws<DogrulamaHatasi>(() => o.Urunler.TopluZam(null, oran));
        Assert.Throws<IsKuraliHatasi>(() => o.Urunler.TopluZam(bosKategori, 10));
        foreach (Rol rol in new[] { Rol.SatisElemani, Rol.Depocu })
        {
            o.RolDegistir(rol);
            Assert.Throws<YetkiHatasi>(() => o.Urunler.TopluZam(null, 10));
        }
        Assert.Equal(285m, o.Urunler.Getir(cimento).SatisFiyati);
    }

    [Fact(DisplayName = "Senaryo 8: Satış elemanı maliyeti ve kârı göremez")]
    public void Satis_elemani_maliyet_goremez()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(100);
        o.Satislar.SatisYap(OdemeTuru.Nakit, null, [new SepetSatiri(cimento, 10, "torba")]);
        Assert.Equal(375m, o.Satislar.Listele(DateTime.Today, DateTime.Today)[0].Kar); // 2850/1,20 − 10×200

        o.RolDegistir(Rol.SatisElemani);
        Assert.All(o.Urunler.Listele(), u => Assert.True(u.Maliyet is null && u.StokDegeri is null));
        Assert.All(o.Satislar.Listele(DateTime.Today, DateTime.Today), s => Assert.Null(s.Kar));
        Assert.Null(o.Ozet.Hazirla().StokDegeri);
        Assert.Throws<YetkiHatasi>(() => o.Urunler.Guncelle(cimento, u => u.SatisFiyati = 1));
        Assert.Throws<YetkiHatasi>(() => o.Stok.MalGirisi(cimento, 1, "torba", 1, null));
        Assert.Throws<YetkiHatasi>(() => o.Musteriler.Ekle(new Musteri("Kaçak", null, true, 1_000_000)));
    }

    [Fact(DisplayName = "Senaryo 9: Silinen ürün listeden kalkar, geçmişte durur")]
    public void Pasif_urun()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(100);
        int satis = o.Satislar.SatisYap(OdemeTuru.Nakit, null, [new SepetSatiri(cimento, 1, "torba")]);
        o.Urunler.AktifligiDegistir(cimento);
        Assert.Empty(o.Urunler.Listele());
        Assert.Single(o.Urunler.Listele(pasiflerDahil: true));
        Assert.Equal("Çimento", o.Satislar.Getir(satis).Satirlar.Single().Urun!.Ad);
        Assert.Throws<IsKuraliHatasi>(() => o.Satislar.SatisYap(OdemeTuru.Nakit, null, [new SepetSatiri(cimento, 1, "torba")]));
    }

    [Fact(DisplayName = "Veresiye: izinsiz müşteriye ve limit üstüne satılmaz")]
    public void Veresiye_kurallari()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(1000), limitli = o.VeresiyeMusteri(3_000);
        int izinsiz = o.Musteriler.Ekle(new Musteri("İzinsiz"));
        Assert.Throws<IsKuraliHatasi>(() => o.Satislar.SatisYap(OdemeTuru.Veresiye, izinsiz, [new SepetSatiri(cimento, 1, "torba")]));
        o.Satislar.SatisYap(OdemeTuru.Veresiye, limitli, [new SepetSatiri(cimento, 10, "torba")]);
        Assert.Throws<RiskLimitiHatasi>(() => o.Satislar.SatisYap(OdemeTuru.Veresiye, limitli, [new SepetSatiri(cimento, 1, "torba")]));
        o.Musteriler.TahsilatAl(limitli, 1_850.50m, null);
        Assert.Equal(999.50m, o.Borc(limitli));
    }

    [Fact(DisplayName = "Hesabı kapanmamış müşteri silinemez, borcu bitince silinir")]
    public void Borclu_musteri_silinemez()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(100), musteri = o.VeresiyeMusteri(5_000);
        o.Satislar.SatisYap(OdemeTuru.Veresiye, musteri, [new SepetSatiri(cimento, 1, "torba")]);
        Assert.Throws<IsKuraliHatasi>(() => o.Musteriler.AktifligiDegistir(musteri));

        o.Musteriler.TahsilatAl(musteri, o.Borc(musteri), null);
        o.Musteriler.AktifligiDegistir(musteri);
        Assert.Empty(o.Musteriler.Listele());
        o.Musteriler.AktifligiDegistir(musteri); // geri getirilebilir
        Assert.Single(o.Musteriler.Listele());
    }

    [Fact(DisplayName = "Aynı anda gelen satışlar stoğu eksiye düşüremez")]
    public async Task Es_zamanli_satis()
    {
        using var o = new TestOrtami();
        int cimento = o.Cimento(10);
        var isler = Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
        {
            try { o.Satislar.SatisYap(OdemeTuru.Nakit, null, [new SepetSatiri(cimento, 3, "torba")]); return true; }
            catch (YetersizStokHatasi) { return false; }
        }));
        bool[] sonuc = await Task.WhenAll(isler);
        Assert.Equal(3, sonuc.Count(x => x)); // 10 torbadan 3'er torba yalnızca 3 kez satılabilir
        Assert.Equal(1m, o.Stok.GuncelStok(cimento));
    }

    [Fact(DisplayName = "Giriş: ilk kurulum, doğru ve yanlış şifre")]
    public void Giris()
    {
        using var o = new TestOrtami();
        Assert.True(o.Kullanicilar.IlkKurulumGerekli());
        o.Kullanicilar.IlkPatronuOlustur("Patron", "Patron Adı", "deneme-sifre");
        Assert.False(o.Kullanicilar.IlkKurulumGerekli());
        Assert.Equal(5, o.Urunler.Kategoriler().Count); // hazır kategoriler
        Assert.Throws<IsKuraliHatasi>(() => o.Kullanicilar.GirisYap("patron", "yanlis"));
        Assert.Equal(Rol.Patron, o.Kullanicilar.GirisYap(" PATRON ", "deneme-sifre").Rol);
    }

    [Fact(DisplayName = "Model ile migration'lar uyumlu")]
    public void Migration_guncel()
    {
        using var db = new YapiStok.Data.TasarimZamaniFabrikasi().CreateDbContext([]);
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
