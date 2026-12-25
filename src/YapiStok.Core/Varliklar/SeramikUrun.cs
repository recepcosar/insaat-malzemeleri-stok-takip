using YapiStok.Core.Yardimcilar;

namespace YapiStok.Core.Varliklar;

/// <summary>
/// Seramik: müşteri m² ister ama mal kutuyla satılır.
/// Bu yüzden çevirme davranışını EZER (override) ve yukarı, tam kutuya yuvarlar.
/// </summary>
public class SeramikUrun : Urun
{
    private SeramikUrun() { }

    public SeramikUrun(string ad, int kategoriId, decimal satisFiyati, decimal kritikStok,
                       decimal kutuMetrekare, decimal kdvOrani = 20)
        : base(ad, kategoriId, satisFiyati, kritikStok, kdvOrani)
        => KutuAyarla(kutuMetrekare);

    /// <summary>Bir kutunun kapladığı alan (m²).</summary>
    public decimal KutuMetrekare { get; private set; } = 1;

    public override string TurAdi => "Seramik";
    public override string AnaBirim => "kutu";

    protected override IReadOnlyDictionary<string, decimal> Carpanlar => new Dictionary<string, decimal>
    {
        ["kutu"] = 1,
        ["m²"] = 1 / KutuMetrekare
    };

    public override decimal AnaBirimeCevir(decimal miktar, string birim)
    {
        // Ata sınıfın hesabını kullan, sonra tam kutuya tamamla: 20 m² ÷ 1,44 = 13,889 → 14 kutu
        decimal kutu = base.AnaBirimeCevir(miktar, birim);
        return Math.Ceiling(kutu);
    }

    public void KutuAyarla(decimal kutuMetrekare)
        => KutuMetrekare = Dogrula.Pozitif(kutuMetrekare, "Kutu metrekaresi");
}
