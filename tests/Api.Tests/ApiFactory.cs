using Application;
using Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Api.Tests;

/// <summary>
/// Fábrica de la API para los tests de integración. Cada instancia usa un archivo SQLite temporal,
/// así los tests no comparten estado ni tocan la base de desarrollo.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath = Path.Combine(
        Path.GetTempPath(),
        $"users-currency-tests-{Guid.NewGuid():N}.db"
    );

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program lee la cadena de conexión antes de Build(), por eso el override va por servicios.
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextFactory<AppDbContext>>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppReadDbContextFactory>();

            var connectionString = $"Data Source={_databasePath}";

            services.AddDbContextFactory<AppDbContext>(options =>
                DatabaseSeeder.Configure(options.UseSqlite(connectionString))
            );
            services.AddSingleton(new AppReadDbContextFactory(connectionString));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        foreach (var suffix in new[] { string.Empty, "-wal", "-shm" })
        {
            var path = _databasePath + suffix;

            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
                // Si una conexión todavía lo tiene abierto, el temporal se limpia al salir.
            }
        }
    }
}
