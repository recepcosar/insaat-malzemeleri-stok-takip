using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;
using YapiStok.Core.Arayuzler;

namespace YapiStok.Business.YapayZeka;

/// <summary>
/// ML.NET ile zaman serisi tahmini. Kullanılan algoritma SSA (Singular Spectrum Analysis):
/// geçmiş satışları eğilim, tekrar eden dalga (örneğin haftalık düzen) ve gürültü olarak ayırır,
/// eğilim ile dalgayı ileri taşıyarak tahmin üretir. Bilgisayarın içinde çalışır, internet istemez.
/// </summary>
public class MlNetTahminMotoru : ITahminMotoru
{
    private const int Pencere = 28; // 4 hafta: haftalık düzeni yakalamaya yeter
    private const float GuvenDuzeyi = 0.90f;

    public string Ad => "ML.NET (SSA)";
    public int EnAzGun => Pencere * 3;

    private class GunlukSatis { public float Miktar { get; set; } }

    private class Cikti
    {
        public float[] Beklenen { get; set; } = [];
        public float[] Alt { get; set; } = [];
        public float[] Ust { get; set; } = [];
    }

    public TahminSonucu TahminEt(IReadOnlyList<float> gunlukSatislar, int gunSayisi)
    {
        if (gunlukSatislar.Count < EnAzGun)
            throw new ArgumentException($"Model için en az {EnAzGun} günlük satış gerekir.", nameof(gunlukSatislar));

        // seed sabit: aynı veriyle her zaman aynı sonuç çıkar
        var ml = new MLContext(seed: 1);
        IDataView veri = ml.Data.LoadFromEnumerable(gunlukSatislar.Select(m => new GunlukSatis { Miktar = m }));

        var hat = ml.Forecasting.ForecastBySsa(
            outputColumnName: nameof(Cikti.Beklenen),
            inputColumnName: nameof(GunlukSatis.Miktar),
            windowSize: Pencere,
            seriesLength: Pencere * 2,
            trainSize: gunlukSatislar.Count,
            horizon: gunSayisi,
            confidenceLevel: GuvenDuzeyi,
            confidenceLowerBoundColumn: nameof(Cikti.Alt),
            confidenceUpperBoundColumn: nameof(Cikti.Ust));

        var model = hat.Fit(veri); // EĞİTİM burada olur
        using var tahminci = model.CreateTimeSeriesEngine<GunlukSatis, Cikti>(ml);
        Cikti cikti = tahminci.Predict();

        return new TahminSonucu(Sifirla(cikti.Beklenen), Sifirla(cikti.Alt), Sifirla(cikti.Ust));
    }

    /// <summary>Eksi satış olmaz; model eksi bulursa sıfır sayılır.</summary>
    private static float[] Sifirla(float[] degerler) => degerler.Select(d => Math.Max(d, 0)).ToArray();
}
