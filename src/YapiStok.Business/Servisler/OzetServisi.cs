using YapiStok.Business.Modeller;
using YapiStok.Core.Arayuzler;
using YapiStok.Core.Varliklar;

namespace YapiStok.Business.Servisler;

/// <summary>Ana ekrandaki rakamlar.</summary>
public class OzetServisi(IIsBirimiFabrikasi fabrika, Oturum oturum, UrunServisi urunler) : TemelServis(fabrika, oturum)
{
    public AnaEkranOzeti Hazirla()
    {
        Oturum.YetkiIste(k => k.SatisYapabilir, "ana ekran özeti");
        DateTime bugun = DateTime.Today, ilkGun = bugun.AddDays(-29), yarin = bugun.AddDays(1);
        var urunListesi = urunler.Listele();
        using var isBirimi = Fabrika.Oku();

        var satislar = isBirimi.Repository<Satis>().Sorgu(s => s.Satirlar)
            .Where(s => s.Tarih >= ilkGun && s.Tarih < yarin && s.Durum == SatisDurumu.Tamamlandi).ToList();
        var bugunkuler = satislar.Where(s => s.Tarih >= bugun).ToList();

        decimal tahsilat = isBirimi.Repository<CariHareket>().Sorgu()
            .Where(h => (h.Tur == CariHareketTuru.Tahsilat || h.Tur == CariHareketTuru.TahsilatIptali)
                        && h.Tarih >= bugun && h.Tarih < yarin).Sum(h => h.Tutar);

        var gunluk = satislar.GroupBy(s => s.Tarih.Date).ToDictionary(g => g.Key, g => g.Sum(s => s.ToplamTutar));
        var son30 = Enumerable.Range(0, 30).Select(i => ilkGun.AddDays(i))
            .Select(gun => new GunlukTutar(gun, gunluk.GetValueOrDefault(gun))).ToList();

        var tumUrunler = isBirimi.Repository<Urun>().Sorgu(u => u.Kategori).ToDictionary(u => u.Id);
        var satirlar = satislar.SelectMany(s => s.Satirlar).ToList();
        var enCok = satirlar.GroupBy(x => x.UrunId)
            .Select(g => new EnCokSatan(tumUrunler[g.Key].Ad, g.Sum(x => x.Tutar)))
            .OrderByDescending(x => x.Tutar).Take(5).ToList();
        var kategoriler = satirlar.GroupBy(x => tumUrunler[x.UrunId].Kategori!.Ad)
            .Select(g => new KategoriSatisi(g.Key, g.Sum(x => x.Tutar)))
            .OrderByDescending(x => x.Tutar).ToList();

        return new AnaEkranOzeti(
            bugunkuler.Sum(s => s.ToplamTutar), bugunkuler.Count,
            bugunkuler.Where(s => s.OdemeTuru != OdemeTuru.Veresiye).Sum(s => s.ToplamTutar) - tahsilat, // tahsilat eksi yazılır
            isBirimi.Repository<CariHareket>().Sorgu().Sum(h => h.Tutar),
            Oturum.Kullanici.MaliyetGorebilir ? urunListesi.Sum(u => u.StokDegeri ?? 0) : null,
            urunListesi.Where(u => u.Kritik).OrderBy(u => u.Stok).ToList(),
            son30, enCok, kategoriler,
            isBirimi.Repository<Satis>().Sorgu().Any(s => s.FisNo.StartsWith(OrnekVeriServisi.FisOnEki)));
    }
}
