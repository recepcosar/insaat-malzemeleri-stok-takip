using YapiStok.Business;
using YapiStok.Business.Servisler;
using YapiStok.Business.YapayZeka;
using YapiStok.Core.Varliklar;
using YapiStok.Data.Depolar;

namespace YapiStok.Tests;

/// <summary>Her test kendi geçici veritabanıyla çalışır; testler birbirini ve gerçek veriyi etkilemez.</summary>
public sealed class TestOrtami : IDisposable
{
    private readonly string _dosya = Path.Combine(Path.GetTempPath(), $"yapistok-test-{Guid.NewGuid():N}.db");

    public IsBirimiFabrikasi Fabrika { get; }
    public Oturum Oturum { get; } = new();
    public KullaniciServisi Kullanicilar { get; }
    public UrunServisi Urunler { get; }
    public StokServisi Stok { get; }
    public MusteriServisi Musteriler { get; }
    public SatisServisi Satislar { get; }
    public OzetServisi Ozet { get; }
    public TahminServisi Tahmin { get; }
    public OrnekVeriServisi OrnekVeri { get; }

    public TestOrtami(Rol rol = Rol.Patron)
    {
        Fabrika = new IsBirimiFabrikasi($"Data Source={_dosya};Pooling=False");
        Fabrika.VeritabaniniHazirla();
        Kullanicilar = new(Fabrika, Oturum);
        Urunler = new(Fabrika, Oturum);
        Stok = new(Fabrika, Oturum);
        Musteriler = new(Fabrika, Oturum);
        Satislar = new(Fabrika, Oturum);
        Ozet = new(Fabrika, Oturum, Urunler);
        Tahmin = new(Fabrika, Oturum, [new MlNetTahminMotoru(), new OrtalamaTahminMotoru()]);
        OrnekVeri = new(Fabrika, Oturum);
        RolDegistir(rol);
    }

    public void RolDegistir(Rol rol) => Oturum.Ac(new Kullanici("test", "Test Kullanıcısı", rol, Guid.NewGuid().ToString()));

    public int KategoriId()
    {
        if (Urunler.Kategoriler().Count == 0) Urunler.KategoriEkle("Genel");
        return Urunler.Kategoriler()[0].Id;
    }

    /// <summary>Tanesi 200 TL'den alınıp 285 TL'ye satılan çimento; stoğuyla birlikte.</summary>
    public int Cimento(decimal stok = 1000)
    {
        int id = Urunler.Ekle(new PaketliUrun("Çimento", KategoriId(), 285, 50, "torba", "palet", 40));
        if (stok > 0) Stok.MalGirisi(id, stok, "torba", 200, null);
        return id;
    }

    public int VeresiyeMusteri(decimal limit = 500_000) => Musteriler.Ekle(new Musteri("Örnek Müşteri", null, true, limit));

    public decimal Borc(int musteriId) => Musteriler.Listele(true).Single(m => m.Id == musteriId).Bakiye;

    public void Dispose()
    {
        foreach (string ek in new[] { "", "-wal", "-shm" })
            if (File.Exists(_dosya + ek)) File.Delete(_dosya + ek);
    }
}
