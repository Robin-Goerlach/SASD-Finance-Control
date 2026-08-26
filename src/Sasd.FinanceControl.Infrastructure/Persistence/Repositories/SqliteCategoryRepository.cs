using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.Categories;
using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Persistence.Repositories;

/// <summary>SQLite implementation of <see cref="ICategoryRepository"/>.</summary>
public sealed class SqliteCategoryRepository : ICategoryRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the repository.</summary>
    public SqliteCategoryRepository(SqliteConnectionFactory connectionFactory, IApplicationClock clock)
    {
        _connectionFactory = connectionFactory;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(category);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO categories (
                id, name, normalized_name, description, parent_id, is_active,
                created_at_utc, updated_at_utc)
            VALUES (
                $id, $name, $normalizedName, $description, $parentId, $isActive,
                $createdAtUtc, $updatedAtUtc);
            """;
        AddParameters(command, category);
        var now = _clock.UtcNow.ToString("O");
        command.Parameters.AddWithValue("$createdAtUtc", now);
        command.Parameters.AddWithValue("$updatedAtUtc", now);

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new DuplicateMasterDataException(
                "Unter derselben übergeordneten Kategorie existiert bereits eine Kategorie mit diesem Namen.",
                exception);
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(Category category, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(category);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE categories
            SET name = $name,
                normalized_name = $normalizedName,
                description = $description,
                parent_id = $parentId,
                is_active = $isActive,
                updated_at_utc = $updatedAtUtc
            WHERE id = $id;
            """;
        AddParameters(command, category);
        command.Parameters.AddWithValue("$updatedAtUtc", _clock.UtcNow.ToString("O"));

        try
        {
            var affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (affected != 1)
            {
                throw new MasterDataNotFoundException("Die Kategorie wurde beim Speichern nicht gefunden.");
            }
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new DuplicateMasterDataException(
                "Unter derselben übergeordneten Kategorie existiert bereits eine Kategorie mit diesem Namen.",
                exception);
        }
    }

    /// <inheritdoc />
    public async Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = CategorySelect + " WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id.ToString("D"));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadCategory(reader) : null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Category>> GetAllAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = CategorySelect +
            (includeInactive ? string.Empty : " WHERE is_active = 1") +
            " ORDER BY name COLLATE NOCASE;";

        var results = new List<Category>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            results.Add(ReadCategory(reader));
        }

        return results;
    }

    private const string CategorySelect =
        """
        SELECT id, name, description, parent_id, is_active
        FROM categories
        """;

    private static void AddParameters(SqliteCommand command, Category category)
    {
        command.Parameters.AddWithValue("$id", category.Id.ToString("D"));
        command.Parameters.AddWithValue("$name", category.Name);
        command.Parameters.AddWithValue("$normalizedName", category.Name.Trim().ToUpperInvariant());
        command.Parameters.AddWithValue("$description", (object?)category.Description ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "$parentId",
            category.ParentId is Guid parentId ? parentId.ToString("D") : DBNull.Value);
        command.Parameters.AddWithValue("$isActive", category.IsActive ? 1 : 0);
    }

    private static Category ReadCategory(SqliteDataReader reader)
        => Category.Restore(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            reader.IsDBNull(2) ? null : reader.GetString(2),
            reader.IsDBNull(3) ? null : Guid.Parse(reader.GetString(3)),
            reader.GetInt32(4) == 1);
}
