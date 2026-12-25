using YapiStok.Core.Hatalar;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.Core.Varliklar;

public enum CariHareketTuru { VeresiyeSatis = 1, Tahsilat = 2, SatisIptali = 3, TahsilatIptali = 4 }

/// <summary>
/// Müşterinin borç/alacak defterindeki bir satır. Artı tutar borcu artırır, eksi tutar azaltır.
/// Kurucu metot private'tır; işaret hatası yapılmasın diye yalnızca aşağıdaki
/// anlamlı metotlarla üretilir (factory method).
/// </summary>
public class CariHareket : TemelVarlik
{
    private CariHareket() { }

    public int MusteriId { get; private set; }
    public Musteri? Musteri { get; private set; }
    public int? SatisId { get; private set; }
    public Satis? Satis { get; private set; }
    public CariHareketTuru Tur { get; private set; }
    public decimal Tutar { get; private set; }
    public DateTime Tarih { get; private set; }
    public string KullaniciAdi { get; private set; } = "";
    public string Aciklama { get; private set; } = "";
    /// <summary>Bu kayıt bir tahsilat iptaliyse, iptal ettiği tahsilat.</summary>
    public int? IptalEdilenId { get; private set; }

    public static CariHareket SatisBorcu(Satis satis, Musteri musteri, string kullaniciAdi)
        => Olustur(musteri, CariHareketTuru.VeresiyeSatis, satis.ToplamTutar, kullaniciAdi,
                   $"{satis.FisNo} numaralı satış", satis.Tarih, satis);

    public static CariHareket SatisIptali(Satis satis, Musteri musteri, string kullaniciAdi)
        => Olustur(musteri, CariHareketTuru.SatisIptali, -satis.ToplamTutar, kullaniciAdi,
                   $"{satis.FisNo} iptali: {satis.IptalNedeni}", DateTime.Now, satis);

    public static CariHareket Tahsilat(Musteri musteri, decimal tutar, string kullaniciAdi,
                                       string? aciklama = null, DateTime? tarih = null)
        => Olustur(musteri, CariHareketTuru.Tahsilat, -Dogrula.Pozitif(tutar, "Tahsilat tutarı"), kullaniciAdi,
                   string.IsNullOrWhiteSpace(aciklama) ? "Tahsilat" : aciklama.Trim(), tarih ?? DateTime.Now, null);

    /// <summary>Yanlış yazılan tahsilatın ters kaydı: tahsilat silinmez, borç aynı tutarda geri yazılır.</summary>
    public static CariHareket TahsilatIptali(CariHareket tahsilat, string kullaniciAdi, string neden)
    {
        if (tahsilat.Tur != CariHareketTuru.Tahsilat)
            throw new IsKuraliHatasi("Buradan yalnızca tahsilat iptal edilir. Satışı, Satışlar ekranından iptal edebilirsin.");

        var ters = Olustur(tahsilat.Musteri!, CariHareketTuru.TahsilatIptali, -tahsilat.Tutar, kullaniciAdi,
                           $"Tahsilat iptali: {Dogrula.BosOlmasin(neden, "İptal nedeni")}", DateTime.Now, null);
        ters.IptalEdilenId = tahsilat.Id;
        return ters;
    }

    private static CariHareket Olustur(Musteri musteri, CariHareketTuru tur, decimal tutar,
                                       string kullaniciAdi, string aciklama, DateTime tarih, Satis? satis)
        => new()
        {
            Musteri = musteri,
            MusteriId = musteri.Id,
            Tur = tur,
            Tutar = tutar,
            KullaniciAdi = kullaniciAdi,
            Aciklama = aciklama,
            Tarih = tarih,
            Satis = satis
        };
}
