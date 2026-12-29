using YapiStok.Core.Varliklar;

namespace YapiStok.Business.Servisler;

/// <summary>Ürün, KDV hariç alış fiyatı ve bir seferde gelen miktar.
/// AzSiparis doluysa son aylarda azar azar mal gelir; kritik stok uyarısı böyle görülür.</summary>
internal record UrunTarifi(Urun Urun, decimal Maliyet, decimal Siparis, decimal? AzSiparis = null);

internal enum Alan { Genel, Seramik, Boya, Tesisat }

/// <summary>Siklik: ne kadar sık alışveriş yaptığı. Firma ve usta sürekli gelir, evini yaptıran yılda birkaç kez.</summary>
internal record MusteriTarifi(Musteri Musteri, Alan Alan, int Siklik);

/// <summary>Müşterinin yapacağı iş: günde ortalama kaç kişi bu iş için gelir, yazın ne kadar artar, sepete ne konur.</summary>
internal record IsTarifi(Alan Alan, double GunlukMusteri, double YazEtkisi, Func<Random, (UrunTarifi Urun, int Miktar)[]> Sepet);

/// <summary>Örnek verinin malzemesi: ürünler, müşteriler ve müşterilerin yaptığı işler. Hepsi uydurmadır.</summary>
internal static class OrnekKatalog
{
    public const string IlkUrun = "Yer Seramiği Gri 60x60";

    /// <param name="k">Kategori numaraları, <see cref="Kategori.Hazirlar"/> sırasıyla.</param>
    public static List<UrunTarifi> Urunler(IReadOnlyList<int> k) =>
    [
        new(new SeramikUrun(IlkUrun, k[0], 620m, 60, 1.44m), 415m, 240),
        new(new SeramikUrun("Duvar Seramiği Beyaz 30x60", k[0], 560m, 50, 1.62m), 375m, 200),
        new(new SeramikUrun("Granit Seramik Krem 60x120", k[0], 1150m, 40, 1.44m), 770m, 120),
        new(new PaketliUrun("PVC Süpürgelik Beyaz 2,5 m", k[1], 280m, 80, "boy", "paket", 10), 175m, 500),
        new(new PaketliUrun("PVC Lambri Beyaz 3 m", k[1], 240m, 50, "boy", "paket", 8), 150m, 320),
        new(new PaketliUrun("PVC Boru Ø50 3 m", k[1], 190m, 40, "boy", "paket", 10), 118m, 200, AzSiparis: 30),
        new(new PaketliUrun("İç Cephe Boyası Beyaz 15 L", k[2], 2950m, 16, "kova", "koli", 2), 1980m, 70, AzSiparis: 12),
        new(new PaketliUrun("Dış Cephe Boyası Beyaz 15 L", k[2], 3900m, 8, "kova", "koli", 2), 2620m, 40),
        new(new PaketliUrun("Seramik Yapıştırıcısı Gri 25 kg", k[3], 385m, 150, "torba", "palet", 50), 255m, 600),
        new(new PaketliUrun("Seramik Yapıştırıcısı Beyaz 25 kg", k[3], 465m, 80, "torba", "palet", 50), 310m, 150, AzSiparis: 50),
        new(new PaketliUrun("Derz Dolgu Beyaz 5 kg", k[4], 430m, 20, "torba", "koli", 4), 270m, 80),
        new(new PaketliUrun("Derz Dolgu Gri 5 kg", k[4], 410m, 20, "torba", "koli", 4), 258m, 60)
    ];

    public static List<MusteriTarifi> Musteriler() =>
    [
        new(new("Kuzeytepe İnşaat Ltd. Şti.", "0500 214 36 58", true, 750_000), Alan.Genel, 30),
        new(new("Akçamlık Yapı Kooperatifi", "0500 318 42 07", true, 500_000), Alan.Genel, 30),
        new(new("Nar Mimarlık ve Dekorasyon", "0500 462 15 90", true, 250_000), Alan.Genel, 15),
        new(new("Papatya Apartmanı Yönetimi", "0500 527 81 34"), Alan.Genel, 2),
        new(new("Kemal Usta (Seramik)", "0500 603 29 71", true, 120_000), Alan.Seramik, 30),
        new(new("Şükrü Usta (Fayans)", "0500 645 70 12", true, 80_000), Alan.Seramik, 20),
        new(new("Çiğdem Boya Dekorasyon", "0500 718 53 46", true, 150_000), Alan.Boya, 20),
        new(new("Hasan Usta (Boya)", "0500 752 08 63", true, 60_000), Alan.Boya, 15),
        new(new("Yıldıztepe Tesisat", "0500 829 64 15", true, 75_000), Alan.Tesisat, 25),
        new(new("Işık Tadilat", "0500 871 30 92", true, 60_000), Alan.Tesisat, 20),
        new(new("Selin Karataş", "0500 934 57 28"), Alan.Genel, 1),
        new(new("Murat Yıldırım", "0500 986 12 40"), Alan.Genel, 1)
    ];

    public static List<IsTarifi> Isler(List<UrunTarifi> urunler)
    {
        UrunTarifi U(string ad) => urunler.Single(u => u.Urun.Ad.StartsWith(ad));
        UrunTarifi gri = U("Seramik Yapıştırıcısı Gri"), beyaz = U("Seramik Yapıştırıcısı Beyaz");

        return
        [
            new(Alan.Seramik, 0.7, 0.3, Doseme(U("Yer Seramiği"), gri, U("Derz Dolgu Gri"), 5, 18)),
            new(Alan.Seramik, 0.6, 0.3, Doseme(U("Duvar Seramiği"), gri, U("Derz Dolgu Beyaz"), 5, 16)),
            new(Alan.Seramik, 0.35, 0.3, Doseme(U("Granit Seramik"), beyaz, U("Derz Dolgu Beyaz"), 6, 20)),
            new(Alan.Seramik, 1.6, 0.4, Tek(gri, 2, 20)),
            new(Alan.Seramik, 0.4, 0.3, Tek(beyaz, 2, 8)),
            new(Alan.Boya, 1.1, 0.3, Tek(U("İç Cephe"), 1, 3)),
            new(Alan.Boya, 0.5, 0.7, Tek(U("Dış Cephe"), 1, 4)),
            new(Alan.Tesisat, 1.1, 0.3, Tek(U("PVC Süpürgelik"), 6, 28)),
            new(Alan.Tesisat, 0.6, 0.2, Tek(U("PVC Lambri"), 8, 30)),
            new(Alan.Tesisat, 1.2, 0.3, Tek(U("PVC Boru"), 2, 8))
        ];
    }

    /// <summary>Seramik döşeyecek müşteri yanında yapıştırıcı ve derz dolgu da alır:
    /// bir torba yapıştırıcı yaklaşık 5 m², 5 kg derz dolgu yaklaşık 15 m² gider.</summary>
    private static Func<Random, (UrunTarifi, int)[]> Doseme(UrunTarifi seramik, UrunTarifi yapistirici, UrunTarifi derz, int enAz, int enCok)
        => rastgele =>
        {
            int kutu = rastgele.Next(enAz, enCok + 1);
            decimal metrekare = kutu * ((SeramikUrun)seramik.Urun).KutuMetrekare;
            return [(seramik, kutu), (yapistirici, (int)Math.Ceiling(metrekare / 5)), (derz, (int)Math.Ceiling(metrekare / 15))];
        };

    private static Func<Random, (UrunTarifi, int)[]> Tek(UrunTarifi urun, int enAz, int enCok)
        => rastgele => [(urun, rastgele.Next(enAz, enCok + 1))];
}
