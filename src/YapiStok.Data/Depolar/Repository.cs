using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using YapiStok.Core.Arayuzler;
using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;

namespace YapiStok.Data.Depolar;

/// <summary>IRepository arayüzünün Entity Framework Core ile yazılmış hali. Tek sınıf, bütün tablolar.</summary>
public class Repository<T>(YapiStokContext db) : IRepository<T> where T : TemelVarlik
{
    public IQueryable<T> Sorgu(params Expression<Func<T, object?>>[] iliskiler)
    {
        IQueryable<T> sorgu = db.Set<T>();
        foreach (var iliski in iliskiler)
            sorgu = sorgu.Include(iliski);
        return sorgu;
    }

    public T Getir(int id)
        => db.Set<T>().Find(id) ?? throw new IsKuraliHatasi("Kayıt bulunamadı. Listeyi yenileyip tekrar dene.");

    public void Ekle(T varlik) => db.Set<T>().Add(varlik);
}
