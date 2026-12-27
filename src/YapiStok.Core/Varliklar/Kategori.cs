using YapiStok.Core.Yardimcilar;

namespace YapiStok.Core.Varliklar;

/// <summary>Ürün kategorisi: Seramik, Boya... Ölçü (60x60) kategori değildir, ürünün adına yazılır.</summary>
public class Kategori : TemelVarlik
{
    /// <summary>İlk kurulumda hazır gelen kategoriler. Kategoriler ekranından değiştirilebilir.</summary>
    public static readonly IReadOnlyList<string> Hazirlar = ["Seramik", "PVC Ürünleri", "Boya", "Kalekim", "Derz Dolgu"];

    private string _ad = "";

    private Kategori() { } // Entity Framework Core için

    public Kategori(string ad) => Ad = ad;

    public string Ad
    {
        get => _ad;
        set => _ad = Dogrula.BosOlmasin(value, "Kategori adı");
    }

    public override string ToString() => Ad;
}
