using System.Linq.Expressions;
using YapiStok.Core.Varliklar;

namespace YapiStok.Core.Arayuzler;

/// <summary>
/// Her varlık türü için ortak veri erişim sözleşmesi (GENERIC + INTERFACE).
/// Tek arayüz Urun, Musteri, Satis... hepsi için çalışır.
/// "where T : TemelVarlik" kısıtı, yalnızca bizim varlıklarımızla kullanılmasını sağlar.
/// </summary>
public interface IRepository<T> where T : TemelVarlik
{
    /// <summary>Sorgu başlatır. İlişkili kayıtlar istenirse parametreyle eklenir.</summary>
    IQueryable<T> Sorgu(params Expression<Func<T, object?>>[] iliskiler);

    /// <summary>Kaydı getirir, yoksa anlaşılır bir hata fırlatır.</summary>
    T Getir(int id);

    void Ekle(T varlik);
}
