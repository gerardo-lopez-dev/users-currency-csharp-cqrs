using Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Api.Tests;

/// <summary>
/// Inserta un usuario con el mismo email justo antes del <c>SaveChanges</c> del handler, para
/// simular la carrera entre dos pedidos que pasaron la verificación previa. El índice único de
/// SQLite decide y el manejador global lo traduce a <c>409</c>.
/// </summary>
internal sealed class DuplicateEmailInterceptor(string email) : SaveChangesInterceptor
{
    private int _fired;

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        if (Volatile.Read(ref _fired) == 0 && IsRaceSave(eventData.Context))
        {
            Interlocked.Exchange(ref _fired, 1);
            await InsertDuplicateAsync(eventData.Context!, cancellationToken);
        }

        return result;
    }

    private bool IsRaceSave(DbContext? context) =>
        context is not null
        && context
            .ChangeTracker.Entries<User>()
            .Any(entry => entry.State == EntityState.Added && entry.Entity.Email == email);

    private async Task InsertDuplicateAsync(DbContext context, CancellationToken cancellationToken)
    {
        var connectionString = context.Database.GetConnectionString()
            ?? throw new InvalidOperationException(
                "La base de prueba no tiene cadena de conexión."
            );

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO Users (Name, Email, IsActive) VALUES ($name, $email, 1);";
        command.Parameters.AddWithValue("$name", "Otro pedido");
        command.Parameters.AddWithValue("$email", email);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
