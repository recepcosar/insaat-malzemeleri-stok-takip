using YapiStok.Core.Arayuzler;

namespace YapiStok.Business.YapayZeka;

/// <summary>Basit yöntem: son günlerin ortalaması aynen devam eder. Hem yedek plan hem kıyas ölçüsü.</summary>
public class OrtalamaTahminMotoru : ITahminMotoru
{
    private const int BakilanGun = 60;

    public string Ad => "Basit ortalama";
    public int EnAzGun => 1;

    public TahminSonucu TahminEt(IReadOnlyList<float> gunlukSatislar, int gunSayisi)
    {
        var son = gunlukSatislar.TakeLast(BakilanGun).ToList();
        float ortalama = son.Count == 0 ? 0 : son.Average();
        var gunler = Enumerable.Repeat(ortalama, gunSayisi).ToArray();
        return new TahminSonucu(gunler, gunler, gunler);
    }
}
