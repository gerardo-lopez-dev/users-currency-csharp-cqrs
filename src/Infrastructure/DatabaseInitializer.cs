using Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

/// <summary>
/// Deja la base lista al arrancar: aplica migraciones y activa WAL. Solo se ejecuta en Development.
/// </summary>
public sealed class DatabaseInitializer(
    IDbContextFactory<AppDbContext> contextFactory,
    ILogger<DatabaseInitializer> logger
)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        await db.Database.MigrateAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken);

        logger.LogInformation("Base de datos lista y en modo WAL.");
    }
}
