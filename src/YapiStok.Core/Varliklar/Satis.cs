using YapiStok.Core.Hatalar;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.Core.Varliklar;

public enum OdemeTuru { Nakit = 1, Kart = 2, Veresiye = 3 }

public enum SatisDurumu { Tamamlandi = 1, IptalEdildi = 2 }

/// <summary>
/// Satış fişi. Satırlarını kendi yönetir: liste dışarıya salt okunur verilir,
/// satır yalnızca <see cref="SatirEkle"/> ile eklenir. Böylece toplam tutar hep doğru kalır (KAPSÜLLEME).
/// </summary>
public class Satis : TemelVarlik
{
    private readonly List<SatisSatiri> _satirlar = [];

    private Satis() { }

    public Satis(string fisNo, OdemeTuru odemeTuru, string kullaniciAdi, Musteri? musteri = null, DateTime? tarih = null)
    {
        if (odemeTuru == OdemeTuru.Veresiye && musteri is null)
            throw new DogrulamaHatasi("Veresiye satış için müşteri seçmelisin.");

        FisNo = Dogrula.BosOlmasin(fisNo, "Fiş numarası");
        OdemeTuru = odemeTuru;
        KullaniciAdi = Dogrula.BosOlmasin(kullaniciAdi, "Kullanıcı");
        Musteri = musteri;
        MusteriId = musteri?.Id;
        Tarih = tarih ?? DateTime.Now;
    }

    public string FisNo { get; private set; } = "";
    public DateTime Tarih { get; private set; }
    public OdemeTuru OdemeTuru { get; private set; }
    public string KullaniciAdi { get; private set; } = "";
    public int? MusteriId { get; private set; }
    public Musteri? Musteri { get; private set; }

    public SatisDurumu Durum { get; private set; } = SatisDurumu.Tamamlandi;
    public string? IptalNedeni { get; private set; }
    public string? IptalEden { get; private set; }
    public DateTime? IptalZamani { get; private set; }

    /// <summary>KDV dahil toplam.</summary>
    public decimal ToplamTutar { get; private set; }

    public IReadOnlyCollection<SatisSatiri> Satirlar => _satirlar;

    /// <summary>Fiyat ve maliyet o anki haliyle satıra KOPYALANIR; sonradan gelen zam eski fişi değiştirmez.</summary>
    public SatisSatiri SatirEkle(Urun urun, decimal miktar, string birim)
    {
        if (Durum == SatisDurumu.IptalEdildi)
            throw new IsKuraliHatasi("İptal edilmiş satışa ürün eklenemez.");

        var satir = new SatisSatiri(urun, miktar, birim);
        _satirlar.Add(satir);
        ToplamTutar = _satirlar.Sum(s => s.Tutar);
        return satir;
    }

    /// <summary>Satış silinmez; durumu değişir, kimin neden iptal ettiği yazılır.</summary>
    public void IptalEt(string kullaniciAdi, string neden)
    {
        if (Durum == SatisDurumu.IptalEdildi)
            throw new IsKuraliHatasi($"{FisNo} zaten iptal edilmiş.");

        IptalNedeni = Dogrula.BosOlmasin(neden, "İptal nedeni");
        IptalEden = kullaniciAdi;
        IptalZamani = DateTime.Now;
        Durum = SatisDurumu.IptalEdildi;
    }
}

/// <summary>Satış fişindeki bir ürün satırı.</summary>
public class SatisSatiri : TemelVarlik
{
    private SatisSatiri() { }

    // internal: satırı yalnızca aynı katmandaki Satis sınıfı üretebilir.
    internal SatisSatiri(Urun urun, decimal miktar, string birim)
    {
        Urun = urun;
        UrunId = urun.Id;
        UrunAdi = urun.Ad;
        Miktar = miktar;
        Birim = birim;
        AnaMiktar = urun.AnaBirimeCevir(miktar, birim); // hangi alt sınıfsa onun hesabı çalışır
        BirimFiyat = urun.SatisFiyati;
        BirimMaliyet = urun.OrtalamaMaliyet;
        KdvOrani = urun.KdvOrani;
        Tutar = Math.Round(AnaMiktar * BirimFiyat, 2, MidpointRounding.AwayFromZero);
    }

    public int SatisId { get; private set; }
    public int UrunId { get; private set; }
    public Urun? Urun { get; private set; }
    /// <summary>Ürünün satış günündeki adı; ürün sonradan yeniden adlandırılsa da eski fiş değişmez.</summary>
    public string UrunAdi { get; private set; } = "";

    public decimal Miktar { get; private set; }
    public string Birim { get; private set; } = "";
    public decimal AnaMiktar { get; private set; }
    public decimal BirimFiyat { get; private set; }
    public decimal BirimMaliyet { get; private set; }
    public decimal KdvOrani { get; private set; }
    public decimal Tutar { get; private set; }

    public decimal KdvHaricTutar => Math.Round(Tutar / (1 + KdvOrani / 100), 2, MidpointRounding.AwayFromZero);
    public decimal KdvTutari => Tutar - KdvHaricTutar;

    /// <summary>KDV hariç satış − maliyet.</summary>
    public decimal Kar => KdvHaricTutar - Math.Round(AnaMiktar * BirimMaliyet, 2, MidpointRounding.AwayFromZero);
}
