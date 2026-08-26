using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.Persistence;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Infrastructure.Persistence.Migrations;

namespace Sasd.FinanceControl.Infrastructure.Persistence;

/// <summary>
/// Creates and migrates the local SQLite database in a deterministic order.
/// </summary>
public sealed class SqliteDatabaseInitializer : IDatabaseInitializer
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IApplicationClock _clock;
    private readonly ILogger<SqliteDatabaseInitializer> _logger;

    /// <summary>Initializes the database migrator.</summary>
    public SqliteDatabaseInitializer(
        SqliteConnectionFactory connectionFactory,
        IApplicationClock clock,
        ILogger<SqliteDatabaseInitializer> logger)
    {
        _connectionFactory = connectionFactory;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        // WAL provides robust crash recovery and allows readers to coexist with
        // a writer. The setting is persisted in the database file.
        await ExecuteNonQueryAsync(connection, "PRAGMA journal_mode = WAL;", cancellationToken)
            .ConfigureAwait(false);

        await EnsureMigrationTableAsync(connection, cancellationToken).ConfigureAwait(false);
        var appliedVersions = await ReadAppliedVersionsAsync(connection, cancellationToken).ConfigureAwait(false);

        foreach (var migration in MigrationCatalog.All.OrderBy(item => item.Version))
        {
            if (appliedVersions.Contains(migration.Version))
            {
                continue;
            }

            _logger.LogInformation(
                "Applying database migration {Version}: {MigrationName}",
                migration.Version,
                migration.Name);

            using var transaction = connection.BeginTransaction();
            try
            {
                await using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    command.CommandText = migration.Sql;
                    await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                await using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    command.CommandText =
                        """
                        INSERT INTO schema_migrations (version, name, applied_at_utc)
                        VALUES ($version, $name, $appliedAtUtc);
                        """;
                    command.Parameters.AddWithValue("$version", migration.Version);
                    command.Parameters.AddWithValue("$name", migration.Name);
                    command.Parameters.AddWithValue("$appliedAtUtc", _clock.UtcNow.ToString("O"));
                    await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }

    private static async Task EnsureMigrationTableAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            CREATE TABLE IF NOT EXISTS schema_migrations (
                version INTEGER NOT NULL PRIMARY KEY,
                name TEXT NOT NULL,
                applied_at_utc TEXT NOT NULL
            );
            """;

        await ExecuteNonQueryAsync(connection, sql, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<HashSet<long>> ReadAppliedVersionsAsync(
        SqliteConnection connection,
        CancellationToken cancellationToken)
    {
        var versions = new HashSet<long>();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT version FROM schema_migrations ORDER BY version;";

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            versions.Add(reader.GetInt64(0));
        }

        return versions;
    }

    private static async Task ExecuteNonQueryAsync(
        SqliteConnection connection,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
