namespace YapiStok.Core.Arayuzler;

/// <summary>
/// Satış tahmini yapan her sınıfın uyacağı sözleşme (STRATEGY kalıbı).
/// İki uygulaması var: ML.NET ile makine öğrenmesi ve basit ortalama.
/// Servis hangisini kullandığını bilmez; biri diğerinin yerine geçebilir.
/// </summary>
public interface ITahminMotoru
{
    string Ad { get; }

    /// <summary>Güvenilir tahmin için en az kaç günlük geçmiş gerektiği.</summary>
    int EnAzGun { get; }

    TahminSonucu TahminEt(IReadOnlyList<float> gunlukSatislar, int gunSayisi);
}

/// <summary>Gün gün tahmin ve güven aralığı.</summary>
public record TahminSonucu(IReadOnlyList<float> Beklenen, IReadOnlyList<float> AltSinir, IReadOnlyList<float> UstSinir)
{
    public decimal Toplam => (decimal)Beklenen.Sum();
}
