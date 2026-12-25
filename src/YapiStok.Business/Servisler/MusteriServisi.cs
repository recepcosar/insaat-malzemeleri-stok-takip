using YapiStok.Business.Modeller;
using YapiStok.Core.Arayuzler;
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
            .OrderBy(m => m.Ad)
            .AsEnumerable()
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

    public void AktifligiDegistir(int id)
    {
        Oturum.YetkiIste(k => k.Yonetebilir, "müşteri silme");
        Guncelle(id, m => { if (m.Aktif) m.PasifeAl(); else m.AktifeAl(); });
    }

    public void TahsilatAl(int musteriId, decimal tutar, string? aciklama)
    {
        Oturum.YetkiIste(k => k.SatisYapabilir, "tahsilat alma");
        using var isBirimi = Fabrika.Yaz();
        var musteri = isBirimi.Repository<Musteri>().Getir(musteriId);
        isBirimi.Repository<CariHareket>().Ekle(CariHareket.Tahsilat(musteri, tutar, KullaniciAdi, aciklama));
        isBirimi.Kaydet();
    }

    public List<EkstreSatiri> Ekstre(int musteriId)
    {
        Oturum.YetkiIste(k => k.SatisYapabilir, "hesap ekstresi");
        using var isBirimi = Fabrika.Oku();
        var hareketler = isBirimi.Repository<CariHareket>().Sorgu()
            .Where(h => h.MusteriId == musteriId).OrderBy(h => h.Tarih).ThenBy(h => h.Id).ToList();

        var satirlar = new List<EkstreSatiri>();
        decimal bakiye = 0;
        foreach (var h in hareketler)
        {
            bakiye += h.Tutar; // yürüyen bakiye
            satirlar.Add(new EkstreSatiri(h.Tarih, h.Aciklama, Math.Max(h.Tutar, 0), Math.Max(-h.Tutar, 0), bakiye, h.KullaniciAdi));
        }
        return satirlar;
    }
}
