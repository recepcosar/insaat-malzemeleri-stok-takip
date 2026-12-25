using YapiStok.Business.Modeller;
using YapiStok.Core.Arayuzler;
using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.Business.Servisler;

public class SatisServisi(IIsBirimiFabrikasi fabrika, Oturum oturum) : TemelServis(fabrika, oturum)
{
    /// <summary>Sepetteki satırın tutarını, satışta kullanılan aynı sınıfla hesaplar; ekran ayrı hesap yapmaz.</summary>
    public SatisSatiri FiyatHesapla(Urun urun, decimal miktar, string birim)
        => new Satis("ÖNİZLEME", OdemeTuru.Nakit, KullaniciAdi).SatirEkle(urun, miktar, birim);

    /// <summary>
    /// Satışı tamamlar. Fiş, stok çıkışları ve veresiye borcu TEK transaction içinde yazılır:
    /// ortada bir hata çıkarsa hiçbiri kaydedilmez.
    /// </summary>
    public int SatisYap(OdemeTuru odemeTuru, int? musteriId, IReadOnlyList<SepetSatiri> sepet)
    {
        Oturum.YetkiIste(k => k.SatisYapabilir, "satış yapma");
        if (sepet.Count == 0) throw new DogrulamaHatasi("Sepet boş. Önce ürün ekle.");

        using var isBirimi = Fabrika.Yaz();
        Musteri? musteri = musteriId is int id ? isBirimi.Repository<Musteri>().Getir(id) : null;
        var satis = new Satis(SiradakiFisNo(isBirimi), odemeTuru, KullaniciAdi, musteri);
        var kalanStok = new Dictionary<int, decimal>(); // aynı ürün sepette iki kez geçebilir

        foreach (var kalem in sepet)
        {
            var urun = isBirimi.Repository<Urun>().Getir(kalem.UrunId);
            if (!urun.Aktif) throw new IsKuraliHatasi($"{urun.Ad} pasif, satılamaz.");

            var satir = satis.SatirEkle(urun, kalem.Miktar, kalem.Birim);

            if (!kalanStok.TryGetValue(urun.Id, out decimal eldeki)) eldeki = EldekiStok(isBirimi, urun.Id);
            if (satir.AnaMiktar > eldeki) throw new YetersizStokHatasi(urun.Ad, eldeki, satir.AnaMiktar, urun.AnaBirim);
            kalanStok[urun.Id] = eldeki - satir.AnaMiktar;

            isBirimi.Repository<StokHareketi>().Ekle(new SatisCikisi(satis, urun, satir.AnaMiktar, KullaniciAdi));
        }

        if (odemeTuru == OdemeTuru.Veresiye)
        {
            musteri!.VeresiyeKontrolEt(Bakiye(isBirimi, musteri.Id), satis.ToplamTutar);
            isBirimi.Repository<CariHareket>().Ekle(CariHareket.SatisBorcu(satis, musteri, KullaniciAdi));
        }

        isBirimi.Repository<Satis>().Ekle(satis);
        isBirimi.Kaydet();
        return satis.Id;
    }

    /// <summary>Satışı silmez; ters kayıtlarla stoğu ve borcu geri alır.</summary>
    public void IptalEt(int satisId, string neden)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "satış iptali");
        using var isBirimi = Fabrika.Yaz();
        var satis = isBirimi.Repository<Satis>().Sorgu(s => s.Musteri, s => s.Satirlar).FirstOrDefault(s => s.Id == satisId)
                    ?? throw new IsKuraliHatasi("Satış bulunamadı.");
        satis.IptalEt(KullaniciAdi, neden);

        foreach (var satir in satis.Satirlar)
        {
            var urun = isBirimi.Repository<Urun>().Getir(satir.UrunId);
            urun.MaliyetiGuncelle(EldekiStok(isBirimi, urun.Id), satir.AnaMiktar, satir.BirimMaliyet);
            isBirimi.Repository<StokHareketi>().Ekle(new SatisIptali(satis, satir, KullaniciAdi, neden));
        }

        if (satis.OdemeTuru == OdemeTuru.Veresiye)
            isBirimi.Repository<CariHareket>().Ekle(CariHareket.SatisIptali(satis, satis.Musteri!, KullaniciAdi));

        isBirimi.Kaydet();
    }

    public List<SatisOzeti> Listele(DateTime baslangic, DateTime bitis)
    {
        Oturum.YetkiIste(k => k.SatisYapabilir, "satışları görme");
        bool karGorur = Oturum.Kullanici.MaliyetGorebilir;
        DateTime son = bitis.Date.AddDays(1);
        using var isBirimi = Fabrika.Oku();
        return isBirimi.Repository<Satis>().Sorgu(s => s.Musteri, s => s.Satirlar)
            .Where(s => s.Tarih >= baslangic.Date && s.Tarih < son)
            .OrderByDescending(s => s.Tarih).ThenByDescending(s => s.Id)
            .AsEnumerable()
            .Select(s => new SatisOzeti(s.Id, s.FisNo, s.Tarih, s.Musteri?.Ad ?? "Peşin müşteri", s.OdemeTuru.Metin(), s.ToplamTutar,
                karGorur ? (s.Durum == SatisDurumu.IptalEdildi ? 0 : s.Satirlar.Sum(x => x.Kar)) : null,
                s.Durum == SatisDurumu.IptalEdildi ? "İptal edildi" : "Tamamlandı", s.IptalNedeni, s.IptalEden, s.KullaniciAdi,
                TurkceMetin.Sadelestir($"{s.FisNo} {s.Musteri?.Ad}")))
            .ToList();
    }

    /// <summary>Fiş yazdırmak için satışı ürünleriyle birlikte getirir.</summary>
    public Satis Getir(int id)
    {
        Oturum.YetkiIste(k => k.SatisYapabilir, "satış fişi");
        using var isBirimi = Fabrika.Oku();
        var satis = isBirimi.Repository<Satis>().Sorgu(s => s.Musteri, s => s.Satirlar).FirstOrDefault(s => s.Id == id)
                    ?? throw new IsKuraliHatasi("Satış bulunamadı.");
        foreach (var satir in satis.Satirlar) isBirimi.Repository<Urun>().Getir(satir.UrunId); // satırdaki Urun dolar
        return satis;
    }

    /// <summary>Fiş numarası: S20261225-0001. Her gün 1'den başlar.</summary>
    private static string SiradakiFisNo(IIsBirimi isBirimi)
    {
        string onEk = $"S{DateTime.Today:yyyyMMdd}-";
        int bugunku = isBirimi.Repository<Satis>().Sorgu().Count(s => s.FisNo.StartsWith(onEk));
        return $"{onEk}{bugunku + 1:0000}";
    }
}
