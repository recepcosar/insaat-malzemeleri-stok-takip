using System.Security.Cryptography;

namespace YapiStok.Core.Yardimcilar;

/// <summary>
/// Şifreyi geri döndürülemeyen bir özete çevirir (PBKDF2). Her şifreye rastgele "tuz" eklenir;
/// bu sayede aynı şifreyi kullanan iki kişinin özeti bile farklı olur.
/// </summary>
public static class SifreOzetleyici
{
    private const int TuzBoyu = 16, OzetBoyu = 32, Tekrar = 210_000;

    public static string Ozetle(string sifre)
    {
        byte[] tuz = RandomNumberGenerator.GetBytes(TuzBoyu);
        return $"{Convert.ToBase64String(tuz)}.{Convert.ToBase64String(Hesapla(sifre, tuz))}";
    }

    public static bool Dogrula(string sifre, string kayitliOzet)
    {
        string[] parcalar = kayitliOzet.Split('.');
        if (parcalar.Length != 2) return false;

        byte[] beklenen = Convert.FromBase64String(parcalar[1]);
        byte[] girilen = Hesapla(sifre, Convert.FromBase64String(parcalar[0]));
        return CryptographicOperations.FixedTimeEquals(beklenen, girilen);
    }

    private static byte[] Hesapla(string sifre, byte[] tuz)
        => Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, Tekrar, HashAlgorithmName.SHA512, OzetBoyu);
}
