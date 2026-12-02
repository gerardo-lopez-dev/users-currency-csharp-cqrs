using Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Api.Health;

/// <summary>
/// Chequeo que usa `/health`, y desde el compose el healthcheck del contenedor: comprueba que la
/// base responde.
/// </summary>
public sealed class DatabaseHealthCheck(IDbContextFactory<AppDbContext> contextFactory)
    : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy("La base responde.")
                : HealthCheckResult.Unhealthy("La base no responde.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("La base no responde.", exception);
        }
    }
}
