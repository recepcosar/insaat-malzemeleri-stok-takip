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
        decimal anaMaliyet = Math.Round(miktar * birimMaliyet / anaMiktar, 4); // ton fiyatından kg fiyatına

        urun.MaliyetiGuncelle(EldekiStok(isBirimi, urunId), anaMiktar, anaMaliyet);
        isBirimi.Repository<StokHareketi>().Ekle(new MalGirisi(urun, anaMiktar, anaMaliyet, KullaniciAdi, aciklama));
        isBirimi.Kaydet();
    }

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
