using YapiStok.Core.Hatalar;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.Core.Varliklar;

/// <summary>
/// Sabit çarpanla paketlenen ürünler: yapıştırıcı (1 palet = 50 torba), süpürgelik (1 paket = 10 boy)...
/// </summary>
public class PaketliUrun : Urun
{
    private PaketliUrun() { }

    public PaketliUrun(string ad, int kategoriId, decimal satisFiyati, decimal kritikStok, string anaBirimAdi,
                       string paketAdi, decimal paketIciMiktar, decimal kdvOrani = 20, bool bolunebilir = false)
        : base(ad, kategoriId, satisFiyati, kritikStok, kdvOrani) // ortak alanları ata sınıf doldurur
    {
        AnaBirimAdi = Dogrula.BosOlmasin(anaBirimAdi, "Ana birim");
        PaketAyarla(paketAdi, paketIciMiktar, bolunebilir);
    }

    /// <summary>
    /// Stok bu birimle tutulur ve yalnızca ürün oluşturulurken verilir. Sonradan "torba" yerine "kg"
    /// yazılabilseydi eski hareketlerdeki 100 torba bir anda 100 kg olurdu.
    /// </summary>
    public string AnaBirimAdi { get; private set; } = "adet";
    public string PaketAdi { get; private set; } = "paket";
    public decimal PaketIciMiktar { get; private set; } = 1;

    /// <summary>Kum 1,5 m³ satılır ama yapıştırıcı 1,5 torba satılmaz.</summary>
    public bool Bolunebilir { get; private set; }

    public override string TurAdi => "Paketli";
    public override string AnaBirim => AnaBirimAdi;

    protected override IReadOnlyDictionary<string, decimal> Carpanlar => new Dictionary<string, decimal>
    {
        [AnaBirimAdi] = 1,
        [PaketAdi] = PaketIciMiktar
    };

    public override decimal AnaBirimeCevir(decimal miktar, string birim)
    {
        decimal sonuc = base.AnaBirimeCevir(miktar, birim);
        if (!Bolunebilir && sonuc != Math.Truncate(sonuc))
            throw new DogrulamaHatasi($"{Ad} bölünmez: {sonuc:#,##0.###} {AnaBirimAdi} olamaz, tam sayı olmalı.");
        return sonuc;
    }

    public void PaketAyarla(string paketAdi, decimal paketIciMiktar, bool bolunebilir)
    {
        paketAdi = Dogrula.BosOlmasin(paketAdi, "Paket adı");
        if (string.Equals(AnaBirimAdi, paketAdi, StringComparison.CurrentCultureIgnoreCase))
            throw new DogrulamaHatasi("Ana birim ile paket adı aynı olamaz.");

        PaketAdi = paketAdi;
        PaketIciMiktar = Dogrula.Pozitif(paketIciMiktar, "Paket içi miktar");
        Bolunebilir = bolunebilir;
    }
}
