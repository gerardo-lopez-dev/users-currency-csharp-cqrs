using Microsoft.Data.Sqlite;

namespace Application;

/// <summary>
/// Resuelve rutas relativas de SQLite contra la raíz del repo, para que <c>dotnet run</c> y
/// <c>dotnet ef</c> trabajen sobre el mismo archivo sin importar desde dónde se invoquen.
/// </summary>
public static class SqliteConnectionStringResolver
{
    private const string SolutionFileName = "UsersCurrency.sln";

    public static string Resolve(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var builder = new SqliteConnectionStringBuilder(connectionString);

        if (
            string.IsNullOrEmpty(builder.DataSource)
            || Path.IsPathRooted(builder.DataSource)
            || builder.DataSource == ":memory:"
        )
        {
            return connectionString;
        }

        builder.DataSource = Path.Combine(FindRepositoryRoot(), builder.DataSource);

        return builder.ConnectionString;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}
