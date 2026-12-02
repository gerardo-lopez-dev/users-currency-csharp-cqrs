using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Application.Common;

/// <summary>
/// Traduce los errores de SQLite que EF Core expone como <see cref="DbUpdateException"/>.
/// El código 19 es <c>SQLITE_CONSTRAINT</c>: el índice único del email o del código de moneda
/// es la última garantía cuando dos pedidos pasan la validación a la vez.
/// </summary>
public static class SqliteErrors
{
    private const int ConstraintErrorCode = 19;

    public static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteErrorCode: ConstraintErrorCode };
}
