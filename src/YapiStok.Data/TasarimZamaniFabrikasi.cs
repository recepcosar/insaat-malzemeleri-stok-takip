using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace YapiStok.Data;

/// <summary>Yalnızca "dotnet ef migrations" komutu kullanır; program çalışırken devreye girmez.</summary>
public class TasarimZamaniFabrikasi : IDesignTimeDbContextFactory<YapiStokContext>
{
    public YapiStokContext CreateDbContext(string[] args)
        => new(new DbContextOptionsBuilder<YapiStokContext>().UseSqlite("Data Source=tasarim.db").Options);
}
