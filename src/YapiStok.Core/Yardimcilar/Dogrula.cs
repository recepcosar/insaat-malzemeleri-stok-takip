using YapiStok.Core.Hatalar;

namespace YapiStok.Core.Yardimcilar;

/// <summary>Girdi doğrulamaları tek yerde. Değer uygunsa geri döner, değilse anlaşılır hata fırlatır.</summary>
public static class Dogrula
{
    public static string BosOlmasin(string? deger, string alan)
        => string.IsNullOrWhiteSpace(deger) ? throw new DogrulamaHatasi($"{alan} boş olamaz.") : deger.Trim();

    public static decimal Pozitif(decimal deger, string alan)
        => deger > 0 ? deger : throw new DogrulamaHatasi($"{alan} sıfırdan büyük olmalı.");

    public static decimal NegatifOlmasin(decimal deger, string alan)
        => deger >= 0 ? deger : throw new DogrulamaHatasi($"{alan} eksi olamaz.");

    public static decimal Aralikta(decimal deger, decimal enAz, decimal enCok, string alan)
        => deger >= enAz && deger <= enCok ? deger : throw new DogrulamaHatasi($"{alan} {enAz:N0} ile {enCok:N0} arasında olmalı.");

    /// <summary>Boş bırakılabilir. Yazılırsa 7-13 rakam olmalı; boşluk, parantez, + ve - serbesttir.</summary>
    public static string? Telefon(string? deger)
    {
        if (string.IsNullOrWhiteSpace(deger)) return null;
        string metin = deger.Trim();
        bool uygun = metin.Count(char.IsAsciiDigit) is >= 7 and <= 13
                     && metin.All(c => char.IsAsciiDigit(c) || " ()+-".Contains(c));
        return uygun ? metin : throw new DogrulamaHatasi("Telefon numarası hatalı. Örnek: 0500 000 00 01");
    }
}
