using Microsoft.Data.Sqlite;

namespace Sasd.FinanceControl.Infrastructure.Persistence;

/// <summary>
/// Creates consistently configured SQLite connections for the local finance
/// database.
/// </summary>
public sealed class SqliteConnectionFactory
{
    private readonly string _connectionString;

    /// <summary>
    /// Initializes the factory for a database file.
    /// </summary>
    /// <param name="databaseFilePath">Absolute or relative SQLite file path.</param>
    public SqliteConnectionFactory(string databaseFilePath)
    {
        if (string.IsNullOrWhiteSpace(databaseFilePath))
        {
            throw new ArgumentException("A database file path is required.", nameof(databaseFilePath));
        }

        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(databaseFilePath),
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = true,
        };

        _connectionString = builder.ToString();
    }

    /// <summary>
    /// Opens a connection and applies connection-local safety settings.
    /// </summary>
    public async Task<SqliteConnection> CreateOpenConnectionAsync(
        CancellationToken cancellationToken = default)
    {
        var connection = new SqliteConnection(_connectionString);

        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            // Foreign-key enforcement is disabled by default in SQLite and must
            // therefore be enabled for each newly opened connection.
            await ExecutePragmaAsync(connection, "PRAGMA foreign_keys = ON;", cancellationToken)
                .ConfigureAwait(false);
            await ExecutePragmaAsync(connection, "PRAGMA busy_timeout = 5000;", cancellationToken)
                .ConfigureAwait(false);
            await ExecutePragmaAsync(connection, "PRAGMA synchronous = FULL;", cancellationToken)
                .ConfigureAwait(false);

            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static async Task ExecutePragmaAsync(
        SqliteConnection connection,
        string commandText,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
