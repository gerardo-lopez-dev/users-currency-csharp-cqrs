using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Application;

/// <summary>
/// Fábrica que usan las herramientas de <c>dotnet ef</c>. Evita correr <c>Program</c>, que valida
/// la API key y aplica migraciones al arrancar.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = SqliteConnectionStringResolver.Resolve(
            Environment.GetEnvironmentVariable("ConnectionStrings__Default")
                ?? "Data Source=users-currency.db"
        );

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString)
            .Options;

        return new AppDbContext(options);
    }
}
