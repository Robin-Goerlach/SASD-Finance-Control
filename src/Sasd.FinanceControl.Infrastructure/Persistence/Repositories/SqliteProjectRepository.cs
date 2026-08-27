using System.Globalization;
using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Reconciliation;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Persistence.Repositories;

/// <summary>SQLite persistence for project master data.</summary>
public sealed class SqliteProjectRepository : IProjectRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the repository.</summary>
    public SqliteProjectRepository(SqliteConnectionFactory connectionFactory, IApplicationClock clock)
    {
        _connectionFactory = connectionFactory;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<string> ReserveNextProjectNumberAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO number_sequences (sequence_name, current_value)
            VALUES ('project', 1)
            ON CONFLICT(sequence_name)
            DO UPDATE SET current_value = current_value + 1
            RETURNING current_value;
            """;
        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        var sequence = Convert.ToInt64(scalar, CultureInfo.InvariantCulture);
        return $"PRJ-{sequence:000000}";
    }

    /// <inheritdoc />
    public async Task AddAsync(FinanceProject project, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO projects (
                id, project_number, name, description, start_date, end_date,
                is_active, created_at_utc, updated_at_utc)
            VALUES (
                $id, $number, $name, $description, $start, $end,
                $active, $created, $updated);
            """;
        AddParameters(command, project);
        var now = _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        command.Parameters.AddWithValue("$created", now);
        command.Parameters.AddWithValue("$updated", now);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task UpdateAsync(FinanceProject project, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE projects
            SET name = $name,
                description = $description,
                start_date = $start,
                end_date = $end,
                is_active = $active,
                updated_at_utc = $updated
            WHERE id = $id;
            """;
        AddParameters(command, project);
        command.Parameters.AddWithValue("$updated", _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
        {
            throw new MasterDataNotFoundException("Das Projekt wurde beim Speichern nicht gefunden.");
        }
    }

    /// <inheritdoc />
    public async Task<FinanceProject?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = SelectSql + " WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id.ToString("D"));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? Read(reader) : null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FinanceProject>> SearchAsync(string? searchText, bool includeInactive, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var conditions = new List<string>();
        if (!includeInactive) conditions.Add("is_active = 1");
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            conditions.Add("(project_number LIKE $search COLLATE NOCASE OR name LIKE $search COLLATE NOCASE OR description LIKE $search COLLATE NOCASE)");
            command.Parameters.AddWithValue("$search", $"%{searchText.Trim()}%");
        }
        command.CommandText = SelectSql
            + (conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions))
            + " ORDER BY is_active DESC, project_number;";
        var result = new List<FinanceProject>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) result.Add(Read(reader));
        return result;
    }

    private const string SelectSql =
        "SELECT id, project_number, name, description, start_date, end_date, is_active FROM projects";

    private static void AddParameters(SqliteCommand command, FinanceProject project)
    {
        command.Parameters.AddWithValue("$id", project.Id.ToString("D"));
        command.Parameters.AddWithValue("$number", project.ProjectNumber);
        command.Parameters.AddWithValue("$name", project.Name);
        AddNullable(command, "$description", project.Description);
        AddNullable(command, "$start", project.StartDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        AddNullable(command, "$end", project.EndDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$active", project.IsActive ? 1 : 0);
    }

    private static FinanceProject Read(SqliteDataReader reader)
        => FinanceProject.Restore(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3),
            ReadDate(reader, 4),
            ReadDate(reader, 5),
            reader.GetInt32(6) == 1);

    private static DateOnly? ReadDate(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal)
            ? null
            : DateOnly.ParseExact(reader.GetString(ordinal), "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static void AddNullable(SqliteCommand command, string name, object? value)
        => command.Parameters.AddWithValue(name, value ?? DBNull.Value);
}
