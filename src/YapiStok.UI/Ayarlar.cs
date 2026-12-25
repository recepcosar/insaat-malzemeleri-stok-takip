using System.Text.Json;

namespace YapiStok.UI;

/// <summary>
/// Ayarları appsettings.json dosyasından okur. O dosya .gitignore'dadır, GitHub'a gitmez;
/// yoksa depodaki örnek dosyadan oluşturulur.
/// </summary>
public class Ayarlar
{
    public string VeritabaniDosyasi { get; init; } = "Veri/yapistok.db";

    public static Ayarlar Oku()
    {
        string klasor = AppContext.BaseDirectory;
        string dosya = Path.Combine(klasor, "appsettings.json");
        if (!File.Exists(dosya)) File.Copy(Path.Combine(klasor, "appsettings.ornek.json"), dosya);
        return JsonSerializer.Deserialize<Ayarlar>(File.ReadAllText(dosya)) ?? new Ayarlar();
    }

    /// <summary>Veritabanının tam yolu. Klasör yoksa oluşturulur.</summary>
    public string VeritabaniYolu()
    {
        string yol = Path.GetFullPath(VeritabaniDosyasi, AppContext.BaseDirectory);
        Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
        return yol;
    }
}
