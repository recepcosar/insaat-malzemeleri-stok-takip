using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using YapiStok.Core.Arayuzler;
using YapiStok.Core.Varliklar;

namespace YapiStok.Data.Depolar;

/// <summary>
/// Bir işin değişikliklerini tek transaction'da toplar.
/// Kaydet çağrılmadan nesne kapanırsa (örneğin hata fırlarsa) hiçbir değişiklik yazılmaz.
/// </summary>
public class IsBirimi : IIsBirimi
{
    private readonly YapiStokContext _db;
    private readonly IDbContextTransaction? _islem;
    private readonly Dictionary<Type, object> _depolar = [];

    public IsBirimi(YapiStokContext db, bool yazma)
    {
        _db = db;
        // SQLite'ta bu satır yazma kilidini hemen alır: stok kontrolü ile kayıt arasına başka satış giremez.
        _islem = yazma ? db.Database.BeginTransaction() : null;
    }

    public IRepository<T> Repository<T>() where T : TemelVarlik
    {
        if (!_depolar.TryGetValue(typeof(T), out object? depo))
            _depolar[typeof(T)] = depo = new Repository<T>(_db);
        return (IRepository<T>)depo;
    }

    public void AraKaydet() => _db.SaveChanges();

    public void Kaydet()
    {
        if (_islem is null)
            throw new InvalidOperationException("Okuma amaçlı iş birimiyle kayıt yapılamaz.");
        _db.SaveChanges();
        _islem.Commit();
    }

    public void Dispose()
    {
        _islem?.Dispose(); // Commit edilmediyse geri alınır (rollback)
        _db.Dispose();
    }
}

public class IsBirimiFabrikasi(string baglantiDizesi) : IIsBirimiFabrikasi
{
    private readonly DbContextOptions<YapiStokContext> _ayarlar =
        new DbContextOptionsBuilder<YapiStokContext>().UseSqlite(baglantiDizesi).Options;

    public IIsBirimi Oku() => new IsBirimi(new YapiStokContext(_ayarlar), yazma: false);

    public IIsBirimi Yaz() => new IsBirimi(new YapiStokContext(_ayarlar), yazma: true);

    /// <summary>Veritabanı yoksa oluşturur, eskiyse son sürüme getirir.</summary>
    public void VeritabaniniHazirla()
    {
        using var db = new YapiStokContext(_ayarlar);
        db.Database.Migrate();
    }
}
