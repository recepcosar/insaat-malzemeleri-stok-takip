using YapiStok.Business.Modeller;
using YapiStok.Core.Arayuzler;
using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;

namespace YapiStok.Business.Servisler;

/// <summary>Mal girişi, fire ve sayım. Hepsi yeni bir StokHareketi ekler; var olan hareket değiştirilmez.</summary>
public class StokServisi(IIsBirimiFabrikasi fabrika, Oturum oturum) : TemelServis(fabrika, oturum)
{
    public decimal GuncelStok(int urunId)
    {
        using var isBirimi = Fabrika.Oku();
        return EldekiStok(isBirimi, urunId);
    }

    /// <param name="birimMaliyet">Girilen birimin (örneğin 1 ton) KDV hariç alış fiyatı.</param>
    public void MalGirisi(int urunId, decimal miktar, string birim, decimal birimMaliyet, string? aciklama)
    {
        Oturum.YetkiIste(k => k.StokIsleyebilir, "mal girişi");
        using var isBirimi = Fabrika.Yaz();
        var urun = isBirimi.Repository<Urun>().Getir(urunId);

        decimal anaMiktar = urun.AnaBirimeCevir(miktar, birim);
        decimal anaMaliyet = Math.Round(miktar * birimMaliyet / anaMiktar, 4, MidpointRounding.AwayFromZero); // ton fiyatından kg fiyatına

        urun.MaliyetiGuncelle(EldekiStok(isBirimi, urunId), anaMiktar, anaMaliyet);
        isBirimi.Repository<StokHareketi>().Ekle(new MalGirisi(urun, anaMiktar, anaMaliyet, KullaniciAdi, aciklama));
        isBirimi.Kaydet();
    }

    /// <summary>
    /// Yanlış yazılan mal girişini ters kayıtla geri alır (silmez) ve ortalama maliyeti
    /// kalan hareketlerden yeniden hesaplar.
    /// </summary>
    public void GirisIptalEt(int hareketId, string neden)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "mal girişi iptali");
        using var isBirimi = Fabrika.Yaz();
        var giris = isBirimi.Repository<MalGirisi>().Sorgu(h => h.Urun).FirstOrDefault(h => h.Id == hareketId)
                    ?? throw new IsKuraliHatasi("Yalnızca mal girişi iptal edilebilir.");
        var urun = giris.Urun!;

        if (isBirimi.Repository<MalGirisiIptali>().Sorgu().Any(h => h.GirisId == hareketId))
            throw new IsKuraliHatasi("Bu mal girişi zaten iptal edilmiş.");
        decimal eldeki = EldekiStok(isBirimi, urun.Id);
        if (giris.Etki > eldeki)
            throw new IsKuraliHatasi($"Bu maldan satılmış: elde {eldeki:#,##0.##} {urun.AnaBirim} var, giriş {giris.Etki:#,##0.##} {urun.AnaBirim}. "
                                     + "Önce doğru girişi ekle, sonra yanlış olanı iptal et.");

        isBirimi.Repository<StokHareketi>().Ekle(new MalGirisiIptali(giris, KullaniciAdi, neden));
        isBirimi.AraKaydet(); // aynı transaction içinde: yeni kayıt aşağıdaki sorguda görünsün

        var hareketler = UrunHareketleri(isBirimi, urun.Id);
        var iptaller = IptalEdilenGirisler(hareketler);
        urun.MaliyetiYenidenHesapla(hareketler.Where(h => h is not MalGirisiIptali && !iptaller.Contains(h.Id)));
        isBirimi.Kaydet();
    }

    /// <summary>Bir ürünün bütün hareketleri ve her birinden sonra kalan stok (müşteri ekstresinin ürün için olanı).</summary>
    public List<StokKartiSatiri> StokKarti(int urunId)
    {
        bool maliyetGorur = Oturum.Kullanici.MaliyetGorebilir;
        using var isBirimi = Fabrika.Oku();
        var hareketler = UrunHareketleri(isBirimi, urunId);
        var iptaller = IptalEdilenGirisler(hareketler);

        var satirlar = new List<StokKartiSatiri>();
        decimal kalan = 0;
        foreach (var h in hareketler)
        {
            kalan += h.Etki; // yürüyen stok
            satirlar.Add(new StokKartiSatiri(h.Id, h.Tarih, h.TurAdi, Math.Max(h.Etki, 0), Math.Max(-h.Etki, 0), kalan,
                maliyetGorur ? h.BirimMaliyet : null, h.Aciklama ?? h.Satis?.FisNo, h.KullaniciAdi,
                h is MalGirisi && !iptaller.Contains(h.Id)));
        }
        return satirlar;
    }

    private static List<StokHareketi> UrunHareketleri(IIsBirimi isBirimi, int urunId)
        => isBirimi.Repository<StokHareketi>().Sorgu(h => h.Satis).Where(h => h.UrunId == urunId)
            .OrderBy(h => h.Tarih).ThenBy(h => h.Id).ToList();

    private static HashSet<int> IptalEdilenGirisler(List<StokHareketi> hareketler)
        => hareketler.OfType<MalGirisiIptali>().Select(h => h.GirisId).ToHashSet();

    public void FireKaydet(int urunId, decimal miktar, string birim, string neden)
    {
        Oturum.YetkiIste(k => k.StokIsleyebilir, "fire kaydı");
        using var isBirimi = Fabrika.Yaz();
        var urun = isBirimi.Repository<Urun>().Getir(urunId);
        decimal anaMiktar = urun.AnaBirimeCevir(miktar, birim);

        decimal eldeki = EldekiStok(isBirimi, urunId);
        if (anaMiktar > eldeki) throw new YetersizStokHatasi(urun.Ad, eldeki, anaMiktar, urun.AnaBirim);

        isBirimi.Repository<StokHareketi>().Ekle(new FireCikisi(urun, anaMiktar, KullaniciAdi, neden));
        isBirimi.Kaydet();
    }

    /// <summary>Rafta sayılan miktar ile kayıtlı stok arasındaki farkı kaydeder. Farkı döndürür (−3 = 3 eksik).</summary>
    public decimal SayimKaydet(int urunId, decimal sayilanAnaMiktar, string neden)
    {
        Oturum.YetkiIste(k => k.StokIsleyebilir, "sayım");
        using var isBirimi = Fabrika.Yaz();
        var urun = isBirimi.Repository<Urun>().Getir(urunId);
        decimal kayitli = EldekiStok(isBirimi, urunId);
        if (sayilanAnaMiktar == kayitli) return 0; // fark yoksa kayda gerek yok
        // Ürünün kendi kuralı sayımda da geçerli: rafta 97,5 torba ya da 12,3 kutu olamaz.
        if (sayilanAnaMiktar > 0 && urun.AnaBirimeCevir(sayilanAnaMiktar, urun.AnaBirim) != sayilanAnaMiktar)
            throw new DogrulamaHatasi($"{urun.Ad} için tam sayı girmelisin ({urun.AnaBirim}).");

        var hareket = new SayimFarki(urun, kayitli, sayilanAnaMiktar, KullaniciAdi, neden);
        isBirimi.Repository<StokHareketi>().Ekle(hareket);
        isBirimi.Kaydet();
        return hareket.Etki;
    }

    public List<StokHareketiOzeti> Hareketler(DateTime baslangic, DateTime bitis, int? urunId = null)
    {
        DateTime son = bitis.Date.AddDays(1);
        using var isBirimi = Fabrika.Oku();
        return isBirimi.Repository<StokHareketi>().Sorgu(h => h.Urun, h => h.Satis)
            .Where(h => h.Tarih >= baslangic.Date && h.Tarih < son && (urunId == null || h.UrunId == urunId))
            .OrderByDescending(h => h.Tarih).ThenByDescending(h => h.Id)
            .AsEnumerable()
            // h.TurAdi: her alt sınıf kendi adını söyler, burada if/switch yazmaya gerek kalmaz.
            .Select(h => new StokHareketiOzeti(h.Tarih, h.Urun!.Ad, h.TurAdi, h.Etki, h.Urun.AnaBirim,
                                               h.Aciklama ?? h.Satis?.FisNo, h.KullaniciAdi))
            .ToList();
    }
}
