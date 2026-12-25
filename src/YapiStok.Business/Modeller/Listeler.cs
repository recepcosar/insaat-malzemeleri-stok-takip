using YapiStok.Core.Varliklar;

namespace YapiStok.Business.Modeller;

// Ekrana giden veriler. record: yalnızca veri taşıyan, sonradan değişmeyen küçük sınıf.
// Maliyet ve kâr alanları, yetkisi olmayan kullanıcıda servis tarafından boş (null) gönderilir.

public record UrunOzeti(int Id, string Ad, string Kategori, string Tur, decimal Stok, string Birim, string StokAciklamasi,
                        decimal KritikStok, decimal SatisFiyati, decimal? Maliyet, decimal? StokDegeri, bool Aktif, string AramaMetni)
{
    public bool Kritik => Stok <= KritikStok;
    public string Durum => !Aktif ? "Pasif" : Stok <= 0 ? "Tükendi" : Kritik ? "Kritik" : "Yeterli";
}

public record StokHareketiOzeti(DateTime Tarih, string Urun, string Tur, decimal Miktar, string Birim, string? Aciklama, string Kullanici);

/// <summary>Stok kartının bir satırı. Kalan: o hareketten sonra elde kalan miktar.</summary>
public record StokKartiSatiri(int Id, DateTime Tarih, string Hareket, decimal Giris, decimal Cikis, decimal Kalan, decimal? BirimMaliyet,
                              string? Aciklama, string Kullanici, bool IptalEdilebilir);

public record MusteriOzeti(int Id, string Ad, string? Telefon, bool VeresiyeIzni, decimal RiskLimiti, decimal Bakiye, bool Aktif, string AramaMetni);

public record EkstreSatiri(int Id, DateTime Tarih, string Aciklama, decimal Borc, decimal Alacak, decimal Bakiye, string Kullanici, bool IptalEdilebilir);

public record SatisOzeti(int Id, string FisNo, DateTime Tarih, string Musteri, string Odeme, decimal Tutar, decimal? Kar,
                         string Durum, string? IptalNedeni, string? IptalEden, string Kullanici, string AramaMetni);

/// <summary>Satış ekranındaki sepetin bir satırı.</summary>
public record SepetSatiri(int UrunId, decimal Miktar, string Birim);

public record GunlukTutar(DateTime Gun, decimal Tutar);

public record EnCokSatan(string Urun, decimal Tutar);

public record KategoriSatisi(string Kategori, decimal Tutar);

public record AnaEkranOzeti(decimal BugunkuSatis, int BugunkuFis, decimal BugunkuTahsilat, decimal ToplamAlacak, decimal? StokDegeri,
                            IReadOnlyList<UrunOzeti> KritikUrunler, IReadOnlyList<GunlukTutar> Son30Gun,
                            IReadOnlyList<EnCokSatan> EnCokSatanlar, IReadOnlyList<KategoriSatisi> KategoriSatislari, bool OrnekVeriVar);

public static class EnumMetinleri
{
    public static string Metin(this OdemeTuru tur) => tur switch
    {
        OdemeTuru.Nakit => "Nakit",
        OdemeTuru.Kart => "Kart",
        OdemeTuru.Veresiye => "Veresiye",
        _ => tur.ToString()
    };

    public static string Metin(this Rol rol) => rol switch
    {
        Rol.Patron => "Patron",
        Rol.SatisElemani => "Satış elemanı",
        Rol.Depocu => "Depocu",
        _ => rol.ToString()
    };
}
