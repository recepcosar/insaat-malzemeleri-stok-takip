using YapiStok.Business.Modeller;
using YapiStok.Core.Arayuzler;
using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.Business.Servisler;

/// <summary>Müşteri kartları, tahsilat ve hesap ekstresi.</summary>
public class MusteriServisi(IIsBirimiFabrikasi fabrika, Oturum oturum) : TemelServis(fabrika, oturum)
{
    public List<MusteriOzeti> Listele(bool pasiflerDahil = false)
    {
        Oturum.YetkiIste(k => k.SatisYapabilir, "müşterileri görme");
        using var isBirimi = Fabrika.Oku();
        var bakiyeler = isBirimi.Repository<CariHareket>().Sorgu()
            .GroupBy(h => h.MusteriId)
            .Select(g => new { MusteriId = g.Key, Bakiye = g.Sum(h => h.Tutar) })
            .ToDictionary(x => x.MusteriId, x => x.Bakiye);

        return isBirimi.Repository<Musteri>().Sorgu()
            .Where(m => m.Aktif || pasiflerDahil)
            .AsEnumerable()
            .OrderBy(m => m.Ad)
            .Select(m => new MusteriOzeti(m.Id, m.Ad, m.Telefon, m.VeresiyeIzni, m.RiskLimiti,
                                          bakiyeler.GetValueOrDefault(m.Id), m.Aktif, TurkceMetin.Sadelestir(m.Ad)))
            .ToList();
    }

    public Musteri Getir(int id)
    {
        using var isBirimi = Fabrika.Oku();
        return isBirimi.Repository<Musteri>().Getir(id);
    }

    public int Ekle(Musteri musteri)
    {
        Oturum.YetkiIste(k => k.SatisYapabilir, "müşteri ekleme");
        VeresiyeYetkisi(false, 0, musteri);
        using var isBirimi = Fabrika.Yaz();
        isBirimi.Repository<Musteri>().Ekle(musteri);
        isBirimi.Kaydet();
        return musteri.Id;
    }

    public void Guncelle(int id, Action<Musteri> degisiklik)
    {
        Oturum.YetkiIste(k => k.SatisYapabilir, "müşteri düzenleme");
        using var isBirimi = Fabrika.Yaz();
        var musteri = isBirimi.Repository<Musteri>().Getir(id);
        bool eskiIzin = musteri.VeresiyeIzni;
        decimal eskiLimit = musteri.RiskLimiti;
        degisiklik(musteri);
        VeresiyeYetkisi(eskiIzin, eskiLimit, musteri);
        isBirimi.Kaydet();
    }

    /// <summary>Veresiye izni ve risk limitini yalnızca patron belirler.</summary>
    private void VeresiyeYetkisi(bool eskiIzin, decimal eskiLimit, Musteri musteri)
    {
        if (musteri.VeresiyeIzni != eskiIzin || musteri.RiskLimiti != eskiLimit)
            Oturum.YetkiIste(k => k.Yonetebilir, "veresiye izni ve risk limiti belirleme");
    }

    /// <summary>Müşteriyi listeden kaldırır ya da geri getirir. Hesabı kapanmamış müşteri kaldırılamaz, yoksa alacak gözden kaçar.</summary>
    public void AktifligiDegistir(int id)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "müşteri silme");
        using var isBirimi = Fabrika.Yaz();
        var musteri = isBirimi.Repository<Musteri>().Getir(id);
        decimal bakiye = Bakiye(isBirimi, id);
        if (musteri.Aktif && bakiye != 0)
            throw new IsKuraliHatasi($"{musteri.Ad} silinemez, hesabı kapanmamış. Bakiye: {bakiye:N2} ₺.");

        if (musteri.Aktif) musteri.PasifeAl(); else musteri.AktifeAl();
        isBirimi.Kaydet();
    }

    public void TahsilatAl(int musteriId, decimal tutar, string? aciklama)
    {
        Oturum.YetkiIste(k => k.SatisYapabilir, "tahsilat alma");
        using var isBirimi = Fabrika.Yaz();
        var musteri = isBirimi.Repository<Musteri>().Getir(musteriId);
        decimal borc = Bakiye(isBirimi, musteriId);
        if (tutar > borc)
            throw new IsKuraliHatasi($"Tahsilat borçtan fazla olamaz. {musteri.Ad} borcu: {Math.Max(borc, 0):N2} ₺.");
        isBirimi.Repository<CariHareket>().Ekle(CariHareket.Tahsilat(musteri, tutar, KullaniciAdi, aciklama));
        isBirimi.Kaydet();
    }

    /// <summary>Yanlış yazılan tahsilatı ters kayıtla geri alır; borç eski haline döner.</summary>
    public void TahsilatIptalEt(int hareketId, string neden)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "tahsilat iptali");
        using var isBirimi = Fabrika.Yaz();
        var depo = isBirimi.Repository<CariHareket>();
        var tahsilat = depo.Sorgu(h => h.Musteri).FirstOrDefault(h => h.Id == hareketId)
                       ?? throw new IsKuraliHatasi("Tahsilat bulunamadı.");
        if (depo.Sorgu().Any(h => h.IptalEdilenId == hareketId)) throw new IsKuraliHatasi("Bu tahsilat zaten iptal edilmiş.");
        depo.Ekle(CariHareket.TahsilatIptali(tahsilat, KullaniciAdi, neden));
        isBirimi.Kaydet();
    }

    public List<EkstreSatiri> Ekstre(int musteriId)
    {
        Oturum.YetkiIste(k => k.SatisYapabilir, "hesap ekstresi");
        using var isBirimi = Fabrika.Oku();
        var hareketler = isBirimi.Repository<CariHareket>().Sorgu()
            .Where(h => h.MusteriId == musteriId).OrderBy(h => h.Tarih).ThenBy(h => h.Id).ToList();

        var iptaller = hareketler.Select(h => h.IptalEdilenId).ToHashSet();

        var satirlar = new List<EkstreSatiri>();
        decimal bakiye = 0;
        foreach (var h in hareketler)
        {
            bakiye += h.Tutar; // yürüyen bakiye
            satirlar.Add(new EkstreSatiri(h.Id, h.Tarih, h.Aciklama, Math.Max(h.Tutar, 0), Math.Max(-h.Tutar, 0), bakiye, h.KullaniciAdi,
                                          h.Tur == CariHareketTuru.Tahsilat && !iptaller.Contains(h.Id)));
        }
        return satirlar;
    }
}
