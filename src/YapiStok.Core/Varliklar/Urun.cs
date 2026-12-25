using YapiStok.Core.Hatalar;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.Core.Varliklar;

/// <summary>
/// Bütün ürünlerin soyut atası. Ortak alanlar burada durur; ürünün hangi birimlerle
/// satıldığı ve bunların nasıl çevrildiği ise alt sınıflara bırakılır (ÇOK BİÇİMLİLİK).
///
/// Bu sınıfta bilerek "Stok" alanı YOKTUR: stok elle yazılamaz,
/// <see cref="StokHareketi"/> kayıtlarının toplamından hesaplanır.
/// </summary>
public abstract class Urun : TemelVarlik
{
    // KAPSÜLLEME: alanlar private, dışarıya doğrulama yapan property'ler açılır.
    private string _ad = "";
    private decimal _satisFiyati;
    private decimal _kdvOrani = 20;
    private decimal _kritikStok;

    protected Urun() { } // Entity Framework Core için

    protected Urun(string ad, int kategoriId, decimal satisFiyati, decimal kritikStok, decimal kdvOrani)
    {
        Ad = ad;
        KategoriId = kategoriId;
        SatisFiyati = satisFiyati;
        KritikStok = kritikStok;
        KdvOrani = kdvOrani;
    }

    public string Ad
    {
        get => _ad;
        set => _ad = Dogrula.BosOlmasin(value, "Ürün adı");
    }

    public int KategoriId { get; set; }
    public Kategori? Kategori { get; private set; }

    /// <summary>Ana birim başına, KDV dahil satış fiyatı.</summary>
    public decimal SatisFiyati
    {
        get => _satisFiyati;
        set => _satisFiyati = Dogrula.NegatifOlmasin(value, "Satış fiyatı");
    }

    /// <summary>KDV oranı, yüzde olarak (20 = %20).</summary>
    public decimal KdvOrani
    {
        get => _kdvOrani;
        set => _kdvOrani = Dogrula.Aralikta(value, 0, 100, "KDV oranı");
    }

    /// <summary>Stok bu miktarın altına inince uyarı verilir (ana birimle).</summary>
    public decimal KritikStok
    {
        get => _kritikStok;
        set => _kritikStok = Dogrula.NegatifOlmasin(value, "Kritik stok");
    }

    /// <summary>
    /// Ana birim başına, KDV hariç ağırlıklı ortalama maliyet.
    /// Dışarıdan değiştirilemez (private set); yalnızca mal girişinde hesaplanır.
    /// </summary>
    public decimal OrtalamaMaliyet { get; private set; }

    // ---- Alt sınıfların doldurmak ZORUNDA olduğu kısım (abstract) ----

    /// <summary>Ekranda görünen tür adı.</summary>
    public abstract string TurAdi { get; }

    /// <summary>Stoğun tutulduğu birim (kg, torba, kutu...).</summary>
    public abstract string AnaBirim { get; }

    /// <summary>Birim adı → "1 birim kaç ana birim eder" tablosu.</summary>
    protected abstract IReadOnlyDictionary<string, decimal> Carpanlar { get; }

    // ---- Ortak davranış ----

    /// <summary>Fiyatı yüzde olarak artırır. Eski satışlar değişmez: satış satırı o günkü fiyatı kopyalamıştır.</summary>
    public void ZamYap(decimal yuzde) => SatisFiyati = ZamliFiyat(SatisFiyati, yuzde);

    /// <summary>Zamlı fiyat, kuruşa yuvarlanmış: 34,50 ₺ + %7,5 = 37,09 ₺.</summary>
    public static decimal ZamliFiyat(decimal fiyat, decimal yuzde)
        => Math.Round(fiyat * (1 + yuzde / 100), 2, MidpointRounding.AwayFromZero);

    /// <summary>Bu ürünün alınıp satılabildiği birimler.</summary>
    public IReadOnlyList<string> Birimler => Carpanlar.Keys.ToList();

    /// <summary>
    /// Girilen miktarı ana birime çevirir. virtual olduğu için bir alt sınıf
    /// farklı davranabilir (bkz. <see cref="SeramikUrun"/>).
    /// </summary>
    public virtual decimal AnaBirimeCevir(decimal miktar, string birim)
    {
        Dogrula.Pozitif(miktar, "Miktar");
        return Math.Round(miktar * CarpanBul(birim), 3, MidpointRounding.AwayFromZero);
    }

    /// <summary>Ana birimdeki miktarı istenen birimle gösterir (20.000 kg → 1.875 boy).</summary>
    public decimal AnaBirimdenCevir(decimal anaMiktar, string birim)
        => Math.Round(anaMiktar / CarpanBul(birim), 3, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Ağırlıklı ortalama maliyet:
    /// (eldeki miktar × eski maliyet + gelen miktar × yeni maliyet) / toplam miktar
    /// </summary>
    public void MaliyetiGuncelle(decimal eldekiStok, decimal gelenMiktar, decimal gelenBirimMaliyet)
    {
        Dogrula.Pozitif(gelenMiktar, "Gelen miktar");
        Dogrula.NegatifOlmasin(gelenBirimMaliyet, "Birim maliyet");

        decimal eldeki = Math.Max(eldekiStok, 0);
        decimal toplamDeger = eldeki * OrtalamaMaliyet + gelenMiktar * gelenBirimMaliyet;
        OrtalamaMaliyet = Math.Round(toplamDeger / (eldeki + gelenMiktar), 4, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Ortalama maliyeti hareketlerden baştan hesaplar. Yanlış bir mal girişi iptal edilince,
    /// o giriş hiç olmamış gibi doğru maliyeti bulmak için kullanılır.
    /// </summary>
    /// <param name="hareketler">Eskiden yeniye sıralı; iptal edilen girişler ayıklanmış.</param>
    public void MaliyetiYenidenHesapla(IEnumerable<StokHareketi> hareketler)
    {
        OrtalamaMaliyet = 0;
        decimal stok = 0;
        foreach (var hareket in hareketler)
        {
            if (hareket.MaliyetiEtkiler) MaliyetiGuncelle(stok, hareket.Etki, hareket.BirimMaliyet);
            stok += hareket.Etki;
        }
    }

    protected decimal CarpanBul(string birim)
        => Carpanlar.TryGetValue(birim, out decimal carpan)
            ? carpan
            : throw new DogrulamaHatasi($"\"{Ad}\" ürünü \"{birim}\" birimiyle işlem görmez.");

    public override string ToString() => Ad;
}
