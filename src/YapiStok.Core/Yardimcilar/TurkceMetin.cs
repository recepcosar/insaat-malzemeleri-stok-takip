using System.Text;

namespace YapiStok.Core.Yardimcilar;

/// <summary>"supurgelik" yazınca "Süpürgelik" bulunabilsin diye metni Türkçe karakterlerden arındırır.</summary>
public static class TurkceMetin
{
    private static readonly Dictionary<char, char> Karsiliklar = new()
    {
        ['ç'] = 'c', ['Ç'] = 'c', ['ğ'] = 'g', ['Ğ'] = 'g', ['ı'] = 'i', ['I'] = 'i', ['İ'] = 'i',
        ['ö'] = 'o', ['Ö'] = 'o', ['ş'] = 's', ['Ş'] = 's', ['ü'] = 'u', ['Ü'] = 'u'
    };

    public static string Sadelestir(string? metin)
    {
        if (string.IsNullOrEmpty(metin)) return "";
        var sonuc = new StringBuilder(metin.Length);
        foreach (char harf in metin)
            sonuc.Append(Karsiliklar.TryGetValue(harf, out char karsilik) ? karsilik : char.ToLowerInvariant(harf));
        return sonuc.ToString();
    }
}
