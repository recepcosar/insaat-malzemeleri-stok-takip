using YapiStok.Core.Hatalar;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.Core.Varliklar;

/// <summary>
/// Sabit çarpanla paketlenen ürünler: çimento (1 palet = 40 torba), tuğla (1 palet = 400 adet)...
/// </summary>
public class PaketliUrun : Urun
{
    private PaketliUrun() { }

    public PaketliUrun(string ad, int kategoriId, decimal satisFiyati, decimal kritikStok,
                       string anaBirimAdi, string paketAdi, decimal paketIciMiktar, decimal kdvOrani = 20)
        : base(ad, kategoriId, satisFiyati, kritikStok, kdvOrani) // ortak alanları ata sınıf doldurur
        => PaketBilgisiAyarla(anaBirimAdi, paketAdi, paketIciMiktar);

    public string AnaBirimAdi { get; private set; } = "adet";
    public string PaketAdi { get; private set; } = "paket";
    public decimal PaketIciMiktar { get; private set; } = 1;

    public override string TurAdi => "Paketli";
    public override string AnaBirim => AnaBirimAdi;

    protected override IReadOnlyDictionary<string, decimal> Carpanlar => new Dictionary<string, decimal>
    {
        [AnaBirimAdi] = 1,
        [PaketAdi] = PaketIciMiktar
    };

    public void PaketBilgisiAyarla(string anaBirimAdi, string paketAdi, decimal paketIciMiktar)
    {
        anaBirimAdi = Dogrula.BosOlmasin(anaBirimAdi, "Ana birim");
        paketAdi = Dogrula.BosOlmasin(paketAdi, "Paket adı");
        if (string.Equals(anaBirimAdi, paketAdi, StringComparison.CurrentCultureIgnoreCase))
            throw new DogrulamaHatasi("Ana birim ile paket adı aynı olamaz.");

        AnaBirimAdi = anaBirimAdi;
        PaketAdi = paketAdi;
        PaketIciMiktar = Dogrula.Pozitif(paketIciMiktar, "Paket içi miktar");
    }
}
