using System.Globalization;
using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Reconciliation;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Persistence.Repositories;

/// <summary>SQLite persistence for cost-centre master data.</summary>
public sealed class SqliteCostCenterRepository : ICostCenterRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IApplicationClock _clock;

    public SqliteCostCenterRepository(SqliteConnectionFactory connectionFactory, IApplicationClock clock)
    {
        _connectionFactory = connectionFactory;
        _clock = clock;
    }

    public async Task AddAsync(CostCenter costCenter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(costCenter);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO cost_centers (id, code, name, description, is_active, created_at_utc, updated_at_utc)
            VALUES ($id, $code, $name, $description, $active, $created, $updated);
            """;
        AddParameters(command, costCenter);
        var now = _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        command.Parameters.AddWithValue("$created", now);
        command.Parameters.AddWithValue("$updated", now);
        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new DuplicateMasterDataException("Diese Kostenstellenkennung ist bereits vorhanden.", exception);
        }
    }

    public async Task UpdateAsync(CostCenter costCenter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(costCenter);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE cost_centers
            SET name = $name, description = $description, is_active = $active, updated_at_utc = $updated
            WHERE id = $id;
            """;
        AddParameters(command, costCenter);
        command.Parameters.AddWithValue("$updated", _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
        {
            throw new MasterDataNotFoundException("Die Kostenstelle wurde beim Speichern nicht gefunden.");
        }
    }

    public async Task<CostCenter?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = SelectSql + " WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id.ToString("D"));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? Read(reader) : null;
    }

    public async Task<IReadOnlyList<CostCenter>> SearchAsync(string? searchText, bool includeInactive, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var conditions = new List<string>();
        if (!includeInactive) conditions.Add("is_active = 1");
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            conditions.Add("(code LIKE $search COLLATE NOCASE OR name LIKE $search COLLATE NOCASE OR description LIKE $search COLLATE NOCASE)");
            command.Parameters.AddWithValue("$search", $"%{searchText.Trim()}%");
        }
        command.CommandText = SelectSql
            + (conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions))
            + " ORDER BY is_active DESC, code;";
        var result = new List<CostCenter>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) result.Add(Read(reader));
        return result;
    }

    public async Task<bool> CodeExistsAsync(string code, Guid? excludingId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM cost_centers WHERE code = $code COLLATE NOCASE" + (excludingId is null ? string.Empty : " AND id <> $id") + ");";
        command.Parameters.AddWithValue("$code", code.Trim());
        if (excludingId is Guid id) command.Parameters.AddWithValue("$id", id.ToString("D"));
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture) == 1L;
    }

    private const string SelectSql = "SELECT id, code, name, description, is_active FROM cost_centers";

    private static void AddParameters(SqliteCommand command, CostCenter costCenter)
    {
        command.Parameters.AddWithValue("$id", costCenter.Id.ToString("D"));
        command.Parameters.AddWithValue("$code", costCenter.Code);
        command.Parameters.AddWithValue("$name", costCenter.Name);
        command.Parameters.AddWithValue("$description", (object?)costCenter.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("$active", costCenter.IsActive ? 1 : 0);
    }

    private static CostCenter Read(SqliteDataReader reader)
        => CostCenter.Restore(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3),
            reader.GetInt32(4) == 1);
}
