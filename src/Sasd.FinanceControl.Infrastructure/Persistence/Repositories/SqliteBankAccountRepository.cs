using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.BankAccounts;
using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Persistence.Repositories;

/// <summary>SQLite implementation of <see cref="IBankAccountRepository"/>.</summary>
public sealed class SqliteBankAccountRepository : IBankAccountRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the repository.</summary>
    public SqliteBankAccountRepository(SqliteConnectionFactory connectionFactory, IApplicationClock clock)
    {
        _connectionFactory = connectionFactory;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task AddAsync(BankAccount account, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(account);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO bank_accounts (
                id, display_name, bank_name, account_holder, iban, bic,
                currency_code, notes, is_active, created_at_utc, updated_at_utc)
            VALUES (
                $id, $displayName, $bankName, $accountHolder, $iban, $bic,
                $currencyCode, $notes, $isActive, $createdAtUtc, $updatedAtUtc);
            """;
        AddParameters(command, account);
        var now = _clock.UtcNow.ToString("O");
        command.Parameters.AddWithValue("$createdAtUtc", now);
        command.Parameters.AddWithValue("$updatedAtUtc", now);

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new DuplicateMasterDataException("Ein Bankkonto mit dieser IBAN ist bereits vorhanden.", exception);
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(BankAccount account, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(account);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE bank_accounts
            SET display_name = $displayName,
                bank_name = $bankName,
                account_holder = $accountHolder,
                iban = $iban,
                bic = $bic,
                currency_code = $currencyCode,
                notes = $notes,
                is_active = $isActive,
                updated_at_utc = $updatedAtUtc
            WHERE id = $id;
            """;
        AddParameters(command, account);
        command.Parameters.AddWithValue("$updatedAtUtc", _clock.UtcNow.ToString("O"));

        try
        {
            var affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (affected != 1)
            {
                throw new MasterDataNotFoundException("Das Bankkonto wurde beim Speichern nicht gefunden.");
            }
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new DuplicateMasterDataException("Ein Bankkonto mit dieser IBAN ist bereits vorhanden.", exception);
        }
    }

    /// <inheritdoc />
    public async Task<BankAccount?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = BankAccountSelect + " WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id.ToString("D"));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadAccount(reader) : null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BankAccount>> SearchAsync(
        string? searchText,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();

        var conditions = new List<string>();
        if (!includeInactive)
        {
            conditions.Add("is_active = 1");
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            conditions.Add(
                "(display_name LIKE $search COLLATE NOCASE " +
                "OR bank_name LIKE $search COLLATE NOCASE " +
                "OR account_holder LIKE $search COLLATE NOCASE " +
                "OR iban LIKE $compactSearch COLLATE NOCASE " +
                "OR bic LIKE $compactSearch COLLATE NOCASE)");
            var trimmedSearch = searchText.Trim();
            command.Parameters.AddWithValue("$search", $"%{trimmedSearch}%");
            command.Parameters.AddWithValue("$compactSearch", $"%{trimmedSearch.Replace(" ", string.Empty)}%");
        }

        command.CommandText = BankAccountSelect +
            (conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions)) +
            " ORDER BY display_name COLLATE NOCASE, bank_name COLLATE NOCASE;";

        var results = new List<BankAccount>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            results.Add(ReadAccount(reader));
        }

        return results;
    }

    private const string BankAccountSelect =
        """
        SELECT id, display_name, bank_name, account_holder, iban, bic,
               currency_code, notes, is_active
        FROM bank_accounts
        """;

    private static void AddParameters(SqliteCommand command, BankAccount account)
    {
        command.Parameters.AddWithValue("$id", account.Id.ToString("D"));
        command.Parameters.AddWithValue("$displayName", account.DisplayName);
        command.Parameters.AddWithValue("$bankName", account.BankName);
        command.Parameters.AddWithValue("$accountHolder", account.AccountHolder);
        command.Parameters.AddWithValue("$iban", account.Iban);
        command.Parameters.AddWithValue("$bic", (object?)account.Bic ?? DBNull.Value);
        command.Parameters.AddWithValue("$currencyCode", account.CurrencyCode);
        command.Parameters.AddWithValue("$notes", (object?)account.Notes ?? DBNull.Value);
        command.Parameters.AddWithValue("$isActive", account.IsActive ? 1 : 0);
    }

    private static BankAccount ReadAccount(SqliteDataReader reader)
        => BankAccount.Restore(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.IsDBNull(5) ? null : reader.GetString(5),
            reader.GetString(6),
            reader.IsDBNull(7) ? null : reader.GetString(7),
            reader.GetInt32(8) == 1);
}
