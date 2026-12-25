using YapiStok.Business;
using YapiStok.Business.Servisler;
using YapiStok.Business.YapayZeka;
using YapiStok.Data.Depolar;

namespace YapiStok.UI;

/// <summary>
/// Katmanların birbirine bağlandığı tek yer. Servisler veritabanını yalnızca arayüz (IIsBirimiFabrikasi)
/// üzerinden tanır; "hangi veritabanı" ve "hangi tahmin motorları" kararı burada verilir.
/// </summary>
public class Uygulama
{
    public Oturum Oturum { get; } = new();
    public KullaniciServisi Kullanicilar { get; }
    public UrunServisi Urunler { get; }
    public StokServisi Stok { get; }
    public MusteriServisi Musteriler { get; }
    public SatisServisi Satislar { get; }
    public OzetServisi Ozet { get; }
    public TahminServisi Tahmin { get; }
    public OrnekVeriServisi OrnekVeri { get; }

    public Uygulama(string veritabaniYolu)
    {
        var fabrika = new IsBirimiFabrikasi($"Data Source={veritabaniYolu}");
        fabrika.VeritabaniniHazirla();

        Kullanicilar = new(fabrika, Oturum);
        Urunler = new(fabrika, Oturum);
        Stok = new(fabrika, Oturum);
        Musteriler = new(fabrika, Oturum);
        Satislar = new(fabrika, Oturum);
        Ozet = new(fabrika, Oturum, Urunler);
        Tahmin = new(fabrika, Oturum, [new MlNetTahminMotoru(), new OrtalamaTahminMotoru()]);
        OrnekVeri = new(fabrika, Oturum);
    }
}
