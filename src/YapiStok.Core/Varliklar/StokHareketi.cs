using YapiStok.Core.Yardimcilar;

namespace YapiStok.Core.Varliklar;

/// <summary>
/// Stoktaki her değişiklik bir hareket kaydıdır; stok bu kayıtların toplamıdır.
/// Hareket eklendikten sonra değiştirilemez (bütün set'ler private). Hata varsa ters kayıt atılır.
/// </summary>
public abstract class StokHareketi : TemelVarlik
{
    protected StokHareketi() { }

    /// <param name="etki">Stoğa etkisi: giriş artı, çıkış eksi (ana birimle).</param>
    protected StokHareketi(Urun urun, decimal etki, decimal birimMaliyet, string kullaniciAdi,
                           string? aciklama, DateTime? tarih)
    {
        Urun = urun;
        UrunId = urun.Id;
        Etki = etki;
        BirimMaliyet = birimMaliyet;
        KullaniciAdi = Dogrula.BosOlmasin(kullaniciAdi, "Kullanıcı");
        Aciklama = aciklama?.Trim();
        Tarih = tarih ?? DateTime.Now;
    }

    public int UrunId { get; private set; }
    public Urun? Urun { get; private set; }

    /// <summary>Stoğa etkisi: +100 = 100 girdi, −40 = 40 çıktı.</summary>
    public decimal Etki { get; private set; }

    public decimal BirimMaliyet { get; private set; }
    public DateTime Tarih { get; private set; }
    public string KullaniciAdi { get; private set; } = "";
    public string? Aciklama { get; private set; }

    /// <summary>Hareket bir satıştan doğduysa o satış.</summary>
    public int? SatisId { get; private set; }
    public Satis? Satis { get; protected set; }

    /// <summary>Her hareket türü kendi adını söyler (çok biçimlilik).</summary>
    public abstract string TurAdi { get; }

    /// <summary>Ortalama maliyeti yalnızca stoğa geri giren mal değiştirir; satış, fire ve sayım değiştirmez.</summary>
    public virtual bool MaliyetiEtkiler => false;
}

/// <summary>Tedarikçiden gelen mal (stok artar).</summary>
public class MalGirisi : StokHareketi
{
    private MalGirisi() { }

    public MalGirisi(Urun urun, decimal miktar, decimal birimMaliyet, string kullaniciAdi,
                     string? aciklama = null, DateTime? tarih = null)
        : base(urun, Dogrula.Pozitif(miktar, "Miktar"), Dogrula.NegatifOlmasin(birimMaliyet, "Birim maliyet"),
               kullaniciAdi, aciklama, tarih) { }

    public override string TurAdi => "Mal girişi";
    public override bool MaliyetiEtkiler => true;
}

/// <summary>Yanlış yazılan mal girişinin TERS KAYDI: giriş silinmez, aynı miktar geri çıkarılır.</summary>
public class MalGirisiIptali : StokHareketi
{
    private MalGirisiIptali() { }

    public MalGirisiIptali(MalGirisi giris, string kullaniciAdi, string neden)
        : base(giris.Urun!, -giris.Etki, giris.BirimMaliyet, kullaniciAdi,
               Dogrula.BosOlmasin(neden, "İptal nedeni"), null)
        => GirisId = giris.Id;

    /// <summary>Hangi mal girişinin iptali olduğu.</summary>
    public int GirisId { get; private set; }

    public override string TurAdi => "Giriş iptali";
}

/// <summary>Satılan mal (stok azalır).</summary>
public class SatisCikisi : StokHareketi
{
    private SatisCikisi() { }

    public SatisCikisi(Satis satis, Urun urun, decimal miktar, string kullaniciAdi)
        : base(urun, -Dogrula.Pozitif(miktar, "Miktar"), urun.OrtalamaMaliyet, kullaniciAdi, null, satis.Tarih)
        => Satis = satis;

    public override string TurAdi => "Satış";
}

/// <summary>İptal edilen satışın TERS KAYDI: eski çıkış silinmez, aynı miktar geri eklenir.</summary>
public class SatisIptali : StokHareketi
{
    private SatisIptali() { }

    public SatisIptali(Satis satis, SatisSatiri satir, string kullaniciAdi, string neden)
        : base(satir.Urun!, satir.AnaMiktar, satir.BirimMaliyet, kullaniciAdi,
               Dogrula.BosOlmasin(neden, "İptal nedeni"), null)
        => Satis = satis;

    public override string TurAdi => "Satış iptali";
    public override bool MaliyetiEtkiler => true;
}

/// <summary>Kırılan, yırtılan, bozulan mal. Nedeni yazılmadan kaydedilemez.</summary>
public class FireCikisi : StokHareketi
{
    private FireCikisi() { }

    public FireCikisi(Urun urun, decimal miktar, string kullaniciAdi, string neden, DateTime? tarih = null)
        : base(urun, -Dogrula.Pozitif(miktar, "Miktar"), urun.OrtalamaMaliyet, kullaniciAdi,
               Dogrula.BosOlmasin(neden, "Fire nedeni"), tarih) { }

    public override string TurAdi => "Fire";
}

/// <summary>Sayımda çıkan fark. Eksik de fazla da olabilir; ikisi de nedeniyle kaydedilir.</summary>
public class SayimFarki : StokHareketi
{
    private SayimFarki() { }

    public SayimFarki(Urun urun, decimal kayitliStok, decimal sayilan, string kullaniciAdi, string neden)
        : base(urun, Dogrula.NegatifOlmasin(sayilan, "Sayılan miktar") - kayitliStok, urun.OrtalamaMaliyet,
               kullaniciAdi, Dogrula.BosOlmasin(neden, "Fark nedeni"), null) { }

    public override string TurAdi => "Sayım farkı";
}
