using Microsoft.EntityFrameworkCore;
using YapiStok.Core.Varliklar;

namespace YapiStok.Data;

/// <summary>
/// C# sınıflarımız ile veritabanı tabloları arasındaki köprü (ORM).
/// Urun ve StokHareketi aileleri "tek tablo" yöntemiyle saklanır (Table Per Hierarchy):
/// bütün alt sınıflar aynı tabloda durur, "Tur" sütunu hangisi olduğunu söyler.
/// </summary>
public class YapiStokContext(DbContextOptions<YapiStokContext> ayarlar) : DbContext(ayarlar)
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Kategori>(k =>
        {
            k.ToTable("Kategoriler");
            k.Property(x => x.Ad).HasMaxLength(60);
        });

        model.Entity<Urun>(u =>
        {
            u.ToTable("Urunler");
            u.Property(x => x.Ad).HasMaxLength(120);
            u.HasOne(x => x.Kategori).WithMany().HasForeignKey(x => x.KategoriId).OnDelete(DeleteBehavior.Restrict);
            u.HasDiscriminator<string>("Tur")
                .HasValue<PaketliUrun>("Paketli")
                .HasValue<DemirUrun>("Demir")
                .HasValue<SeramikUrun>("Seramik");
        });
        model.Entity<PaketliUrun>();
        model.Entity<DemirUrun>();
        model.Entity<SeramikUrun>();

        model.Entity<StokHareketi>(h =>
        {
            h.ToTable("StokHareketleri");
            h.HasOne(x => x.Urun).WithMany().HasForeignKey(x => x.UrunId).OnDelete(DeleteBehavior.Restrict);
            h.HasOne(x => x.Satis).WithMany().HasForeignKey(x => x.SatisId).OnDelete(DeleteBehavior.Restrict);
            h.HasIndex(x => new { x.UrunId, x.Tarih });
            h.HasDiscriminator<string>("Tur")
                .HasValue<MalGirisi>("MalGirisi")
                .HasValue<MalGirisiIptali>("MalGirisiIptali")
                .HasValue<SatisCikisi>("SatisCikisi")
                .HasValue<SatisIptali>("SatisIptali")
                .HasValue<FireCikisi>("Fire")
                .HasValue<SayimFarki>("SayimFarki");
        });

        // Bire bir ilişki: bir mal girişinin en fazla bir iptali olabilir, bunu veritabanı da denetler.
        model.Entity<MalGirisiIptali>().HasOne<MalGirisi>().WithOne()
            .HasForeignKey<MalGirisiIptali>(x => x.GirisId).OnDelete(DeleteBehavior.Restrict);

        model.Entity<Musteri>(m =>
        {
            m.ToTable("Musteriler");
            m.Property(x => x.Ad).HasMaxLength(120);
            m.Property(x => x.Telefon).HasMaxLength(20);
        });

        model.Entity<CariHareket>(c =>
        {
            c.ToTable("CariHareketler");
            c.HasOne(x => x.Musteri).WithMany().HasForeignKey(x => x.MusteriId).OnDelete(DeleteBehavior.Restrict);
            c.HasOne(x => x.Satis).WithMany().HasForeignKey(x => x.SatisId).OnDelete(DeleteBehavior.Restrict);
            c.HasOne<CariHareket>().WithOne().HasForeignKey<CariHareket>(x => x.IptalEdilenId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Satis>(s =>
        {
            s.ToTable("Satislar");
            s.Property(x => x.FisNo).HasMaxLength(30);
            s.HasIndex(x => x.FisNo).IsUnique();
            s.HasIndex(x => x.Tarih);
            s.HasOne(x => x.Musteri).WithMany().HasForeignKey(x => x.MusteriId).OnDelete(DeleteBehavior.Restrict);
            s.HasMany(x => x.Satirlar).WithOne().HasForeignKey(x => x.SatisId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<SatisSatiri>(s =>
        {
            s.ToTable("SatisSatirlari");
            s.Property(x => x.UrunAdi).HasMaxLength(120);
            s.HasOne(x => x.Urun).WithMany().HasForeignKey(x => x.UrunId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Kullanici>(k =>
        {
            k.ToTable("Kullanicilar");
            k.Property(x => x.KullaniciAdi).HasMaxLength(40);
            k.HasIndex(x => x.KullaniciAdi).IsUnique();
        });
    }
}
