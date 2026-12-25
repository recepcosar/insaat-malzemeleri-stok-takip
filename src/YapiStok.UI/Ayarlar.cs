using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using YapiStok.UI.Ortak;

namespace YapiStok.UI;

/// <summary>
/// Ayarları appsettings.json dosyasından okur. O dosya .gitignore'dadır, GitHub'a gitmez;
/// yoksa depodaki örnek dosyadan oluşturulur.
/// </summary>
public class Ayarlar
{
    private static readonly string Dosya = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
    private static readonly JsonSerializerOptions Yazim = new() { WriteIndented = true, Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    public string VeritabaniDosyasi { get; init; } = "Veri/yapistok.db";
    public string Tema { get; set; } = Temalar.Varsayilan;

    public static Ayarlar Oku()
    {
        if (!File.Exists(Dosya)) File.Copy(Path.Combine(AppContext.BaseDirectory, "appsettings.ornek.json"), Dosya);
        return JsonSerializer.Deserialize<Ayarlar>(File.ReadAllText(Dosya)) ?? new Ayarlar();
    }

    public void Kaydet() => File.WriteAllText(Dosya, JsonSerializer.Serialize(this, Yazim));

    /// <summary>Veritabanının tam yolu. Klasör yoksa oluşturulur.</summary>
    public string VeritabaniYolu()
    {
        string yol = Path.GetFullPath(VeritabaniDosyasi, AppContext.BaseDirectory);
        Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
        return yol;
    }
}
