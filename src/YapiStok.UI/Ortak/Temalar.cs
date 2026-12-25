using DevExpress.LookAndFeel;

namespace YapiStok.UI.Ortak;

/// <summary>
/// Programın görünümleri. DevExpress'te renkler formlarda değil "skin"de durur; tek satırla bütün pencereler değişir.
/// Sözlükte her adın karşısında bir metot var: yeni tema eklemek için bir satır yazmak yeter.
/// </summary>
public static class Temalar
{
    public const string Varsayilan = "Açık";

    private static readonly Dictionary<string, Action> Liste = new()
    {
        [Varsayilan] = () => UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Default),
        ["Koyu"] = () => UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Darkness),
        ["Mavi"] = () => UserLookAndFeel.Default.SetSkinStyle(SkinStyle.Office2010Blue)
    };

    public static IEnumerable<string> Adlar => Liste.Keys;

    /// <summary>Tanınmayan bir ad gelirse (ayar dosyası elle bozulmuşsa) varsayılan temayı kullanır.</summary>
    public static void Uygula(string ad)
        => (Liste.GetValueOrDefault(ad) ?? Liste[Varsayilan])();
}
