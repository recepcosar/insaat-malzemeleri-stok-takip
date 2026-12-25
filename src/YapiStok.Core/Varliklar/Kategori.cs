using YapiStok.Core.Yardimcilar;

namespace YapiStok.Core.Varliklar;

/// <summary>Ürün kategorisi: Çimento, Demir, Seramik...</summary>
public class Kategori : TemelVarlik
{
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
