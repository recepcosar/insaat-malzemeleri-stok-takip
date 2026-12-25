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
}
