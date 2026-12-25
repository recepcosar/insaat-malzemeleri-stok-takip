using YapiStok.Core.Yardimcilar;

namespace YapiStok.Core.Varliklar;

/// <summary>
/// İnşaat demiri. Çarpanı sabit bir sayı değil, FORMÜLDEN gelir:
/// teorik ağırlık (kg/m) = çap² / 162. Örnek: Ø12 → 144/162 = 0,889 kg/m → 12 m boy = 10,667 kg.
/// </summary>
public class DemirUrun : Urun
{
    private DemirUrun() { }

    public DemirUrun(string ad, int kategoriId, decimal satisFiyati, decimal kritikStok,
                     decimal capMm, decimal boyMetre = 12, decimal kdvOrani = 20)
        : base(ad, kategoriId, satisFiyati, kritikStok, kdvOrani)
        => OlcuAyarla(capMm, boyMetre);

    public decimal CapMm { get; private set; }
    public decimal BoyMetre { get; private set; }

    public decimal MetreAgirligi => CapMm * CapMm / 162m;
    public decimal BoyAgirligi => MetreAgirligi * BoyMetre;

    public override string TurAdi => "Demir";
    public override string AnaBirim => "kg";

    protected override IReadOnlyDictionary<string, decimal> Carpanlar => new Dictionary<string, decimal>
    {
        ["kg"] = 1,
        ["ton"] = 1000,
        ["boy"] = BoyAgirligi
    };

    public void OlcuAyarla(decimal capMm, decimal boyMetre)
    {
        CapMm = Dogrula.Aralikta(capMm, 6, 50, "Demir çapı (mm)");
        BoyMetre = Dogrula.Pozitif(boyMetre, "Boy uzunluğu");
    }
}
