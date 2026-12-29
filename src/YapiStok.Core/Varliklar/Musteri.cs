using YapiStok.Core.Hatalar;
using YapiStok.Core.Yardimcilar;

namespace YapiStok.Core.Varliklar;

/// <summary>Müşteri kartı. Bakiye burada tutulmaz, <see cref="CariHareket"/> toplamından hesaplanır.</summary>
public class Musteri : TemelVarlik
{
    private string _ad = "";
    private string? _telefon;
    private decimal _riskLimiti;

    private Musteri() { }

    public Musteri(string ad, string? telefon = null, bool veresiyeIzni = false, decimal riskLimiti = 0)
    {
        Ad = ad;
        Telefon = telefon;
        VeresiyeIzni = veresiyeIzni;
        RiskLimiti = riskLimiti;
    }

    public string Ad
    {
        get => _ad;
        set => _ad = Dogrula.BosOlmasin(value, "Müşteri adı");
    }

    public string? Telefon
    {
        get => _telefon;
        set => _telefon = Dogrula.Telefon(value);
    }

    /// <summary>Veresiye herkese verilmez; önce karttan izin açılmalıdır.</summary>
    public bool VeresiyeIzni { get; set; }

    /// <summary>Müşterinin en fazla ne kadar borçlanabileceği (TL).</summary>
    public decimal RiskLimiti
    {
        get => _riskLimiti;
        set => _riskLimiti = Dogrula.NegatifOlmasin(value, "Risk limiti");
    }

    /// <summary>Kural müşteriye aittir, o yüzden kontrolü de kendisi yapar. Uygun değilse hata fırlatır.</summary>
    public void VeresiyeKontrolEt(decimal mevcutBorc, decimal yeniBorc)
    {
        if (!VeresiyeIzni)
            throw new IsKuraliHatasi($"{Ad} için veresiye izni yok. Müşteri kartından açılabilir.");

        if (mevcutBorc + yeniBorc > RiskLimiti)
            throw new RiskLimitiHatasi(Ad, RiskLimiti, mevcutBorc, yeniBorc);
    }

    public override string ToString() => Ad;
}
