namespace YapiStok.Core.Varliklar;

/// <summary>
/// Veritabanında saklanan bütün sınıfların ortak atası (KALITIM).
/// Her kayıtta olması gereken kimlik, zaman ve aktiflik bilgisi bir kez burada yazılır.
/// abstract olduğu için tek başına nesnesi üretilemez.
/// </summary>
public abstract class TemelVarlik
{
    public int Id { get; private set; }

    public DateTime OlusturmaZamani { get; protected set; } = DateTime.Now;

    /// <summary>
    /// "Silinen" kayıt veritabanından kaldırılmaz, pasife alınır (soft delete).
    /// Böylece silinen bir ürünün geçmiş satışları bozulmaz.
    /// </summary>
    public bool Aktif { get; private set; } = true;

    public void PasifeAl() => Aktif = false;

    public void AktifeAl() => Aktif = true;
}
