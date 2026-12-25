using YapiStok.Core.Varliklar;

namespace YapiStok.Core.Arayuzler;

/// <summary>
/// Tek bir işin bütün veritabanı değişikliklerini toplar (Unit of Work).
/// Örnek: satışta fiş, stok çıkışı ve müşteri borcu ya HEP BİRLİKTE yazılır ya da hiçbiri yazılmaz.
/// </summary>
public interface IIsBirimi : IDisposable
{
    IRepository<T> Repository<T>() where T : TemelVarlik;

    /// <summary>
    /// Kayıtları yazar ama kalıcı yapmaz. Yeni kaydın Id'si gerektiğinde kullanılır;
    /// Kaydet çağrılmazsa bunlar da geri alınır.
    /// </summary>
    void AraKaydet();

    /// <summary>Değişiklikleri kalıcı yapar. Çağrılmazsa hiçbir şey yazılmaz.</summary>
    void Kaydet();
}

/// <summary>İş mantığı veritabanının ne olduğunu bilmez; iş birimini buradan ister.</summary>
public interface IIsBirimiFabrikasi
{
    /// <summary>Yalnızca okumak için.</summary>
    IIsBirimi Oku();

    /// <summary>Kontrol edip yazmak için: iş bitene kadar başka kimse yazamaz.</summary>
    IIsBirimi Yaz();
}
