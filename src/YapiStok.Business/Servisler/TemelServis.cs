using YapiStok.Core.Arayuzler;
using YapiStok.Core.Varliklar;

namespace YapiStok.Business.Servisler;

/// <summary>Bütün servislerin ortak atası: veritabanına erişim ve oturum bilgisi.</summary>
public abstract class TemelServis(IIsBirimiFabrikasi fabrika, Oturum oturum)
{
    protected IIsBirimiFabrikasi Fabrika { get; } = fabrika;
    protected Oturum Oturum { get; } = oturum;
    protected string KullaniciAdi => Oturum.Kullanici.KullaniciAdi;

    /// <summary>Bir ürünün eldeki stoğu = hareketlerin toplamı.</summary>
    protected static decimal EldekiStok(IIsBirimi isBirimi, int urunId)
        => isBirimi.Repository<StokHareketi>().Sorgu().Where(h => h.UrunId == urunId).Sum(h => h.Etki);

    /// <summary>Bir müşterinin borcu = cari hareketlerin toplamı.</summary>
    protected static decimal Bakiye(IIsBirimi isBirimi, int musteriId)
        => isBirimi.Repository<CariHareket>().Sorgu().Where(h => h.MusteriId == musteriId).Sum(h => h.Tutar);
}
