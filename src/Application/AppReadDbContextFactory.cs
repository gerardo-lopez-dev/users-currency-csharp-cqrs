using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Application;

/// <summary>
/// Contexto de lectura: misma base, conexión en <c>Mode=ReadOnly</c> y sin seguimiento de cambios.
/// Es un tipo propio porque <c>AddDbContextFactory</c> registra una sola fábrica por contexto.
/// </summary>
public sealed class AppReadDbContextFactory
{
    private readonly DbContextOptions<AppDbContext> _options;

    public AppReadDbContextFactory(string connectionString)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString)
        {
            Mode = SqliteOpenMode.ReadOnly,
        };

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(builder.ConnectionString)
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options;
    }

    public AppDbContext CreateDbContext() => new(_options);
}
