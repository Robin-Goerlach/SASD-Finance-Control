using System.Globalization;
using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.Banking;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Persistence.Repositories;

/// <summary>SQLite persistence for immutable statements and bank transactions.</summary>
public sealed class SqliteBankingRepository : IBankingRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;

    /// <summary>Initializes the repository.</summary>
    public SqliteBankingRepository(SqliteConnectionFactory connectionFactory)
        => _connectionFactory = connectionFactory;

    /// <inheritdoc />
    public async Task<BankStatement?> GetStatementByFileHashAsync(Guid bankAccountId, string fileSha256, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = StatementSelect + " WHERE bank_account_id = $accountId AND file_sha256 = $hash COLLATE NOCASE;";
        command.Parameters.AddWithValue("$accountId", bankAccountId.ToString("D"));
        command.Parameters.AddWithValue("$hash", fileSha256);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadStatement(reader) : null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlySet<string>> GetExistingTransactionHashesAsync(IReadOnlyCollection<string> transactionHashes, CancellationToken cancellationToken = default)
    {
        if (transactionHashes.Count == 0)
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var batch in transactionHashes.Distinct(StringComparer.OrdinalIgnoreCase).Chunk(400))
        {
            await using var command = connection.CreateCommand();
            var names = new List<string>();
            var index = 0;
            foreach (var hash in batch)
            {
                var name = "$h" + index++;
                names.Add(name);
                command.Parameters.AddWithValue(name, hash);
            }
            command.CommandText = $"SELECT transaction_hash FROM bank_transactions WHERE transaction_hash IN ({string.Join(",", names)});";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(reader.GetString(0));
            }
        }
        return result;
    }

    /// <inheritdoc />
    public async Task<BankStatementPersistenceResult> ImportAsync(BankStatement statement, IReadOnlyList<BankStatementTransactionImport> transactions, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(statement);
        ArgumentNullException.ThrowIfNull(transactions);

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        // Microsoft.Data.Sqlite exposes a concrete SqliteTransaction here. Using
        // the synchronous begin call avoids an unnecessary DbTransaction cast;
        // all actual database I/O below remains asynchronous.
        using var transaction = connection.BeginTransaction();
        try
        {
            var existing = await GetStatementWithinTransactionAsync(connection, transaction, statement.BankAccountId, statement.FileSha256, cancellationToken).ConfigureAwait(false);
            if (existing is not null)
            {
                await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                return new BankStatementPersistenceResult(existing, true, transactions.Count, 0, transactions.Count);
            }

            await InsertStatementAsync(connection, transaction, statement, cancellationToken).ConfigureAwait(false);
            var newCount = 0;
            var reusedCount = 0;
            foreach (var item in transactions)
            {
                var id = await FindTransactionIdAsync(connection, transaction, item.Transaction.TransactionHash, cancellationToken).ConfigureAwait(false);
                if (id is null)
                {
                    id = await InsertTransactionAsync(connection, transaction, item.Transaction, cancellationToken).ConfigureAwait(false);
                    newCount++;
                }
                else
                {
                    reusedCount++;
                }

                await InsertStatementTransactionAsync(connection, transaction, statement.Id, id.Value, item.SourceRowNumber, cancellationToken).ConfigureAwait(false);
            }

            // Keep the Milestone 3 semantic link in the same SQLite transaction
            // as the Banking import so document metadata cannot drift from the statement.
            await using (var linkCommand = connection.CreateCommand())
            {
                linkCommand.Transaction = transaction;
                linkCommand.CommandText =
                    "INSERT OR IGNORE INTO document_links (id, document_id, linked_entity_type, linked_entity_id, created_at_utc) " +
                    "VALUES ($id, $documentId, 'BankStatement', $statementId, $createdAtUtc);";
                linkCommand.Parameters.AddWithValue("$id", Guid.NewGuid().ToString("D"));
                linkCommand.Parameters.AddWithValue("$documentId", statement.OriginalDocumentId.ToString("D"));
                linkCommand.Parameters.AddWithValue("$statementId", statement.Id.ToString("D"));
                linkCommand.Parameters.AddWithValue("$createdAtUtc", statement.ImportedAtUtc.ToString("O"));
                await linkCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return new BankStatementPersistenceResult(statement, false, transactions.Count, newCount, reusedCount);
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (SqliteException)
            {
                // Preserve the original import failure. A rollback error is a
                // secondary failure and must not hide the primary exception.
            }

            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BankStatementSummary>> SearchStatementsAsync(BankStatementSearchCriteria criteria, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var conditions = new List<string>();
        if (criteria.BankAccountId is Guid accountId)
        {
            conditions.Add("s.bank_account_id = $accountId");
            command.Parameters.AddWithValue("$accountId", accountId.ToString("D"));
        }
        if (!string.IsNullOrWhiteSpace(criteria.SearchText))
        {
            conditions.Add("(s.source_file_name LIKE $search COLLATE NOCASE OR s.statement_number LIKE $search COLLATE NOCASE OR s.file_sha256 LIKE $search COLLATE NOCASE)");
            command.Parameters.AddWithValue("$search", $"%{criteria.SearchText.Trim()}%");
        }
        command.CommandText =
            "SELECT s.id, s.bank_account_id, s.source_file_name, s.file_sha256, s.import_source, s.original_document_id, " +
            "s.period_from, s.period_to, s.statement_number, s.opening_balance, s.closing_balance, s.currency_code, s.imported_at_utc, " +
            "COUNT(st.bank_transaction_id) AS transaction_count " +
            "FROM bank_statements s LEFT JOIN bank_statement_transactions st ON st.bank_statement_id = s.id"
            + (conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions))
            + " GROUP BY s.id ORDER BY COALESCE(s.period_to, substr(s.imported_at_utc,1,10)) DESC, s.imported_at_utc DESC;";

        var result = new List<BankStatementSummary>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            result.Add(new BankStatementSummary(ReadStatement(reader), checked((int)reader.GetInt64(13))));
        }
        return result;
    }

    /// <inheritdoc />
    public async Task<BankTransaction?> GetTransactionByIdAsync(int bankTransactionId, CancellationToken cancellationToken = default)
    {
        if (bankTransactionId <= 0)
        {
            return null;
        }

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = TransactionSelect + " WHERE id = $id;";
        command.Parameters.AddWithValue("$id", bankTransactionId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadTransaction(reader) : null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BankTransaction>> SearchTransactionsAsync(BankTransactionSearchCriteria criteria, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var conditions = new List<string>();
        if (criteria.BankAccountId is Guid accountId)
        {
            conditions.Add("bank_account_id = $accountId");
            command.Parameters.AddWithValue("$accountId", accountId.ToString("D"));
        }
        if (criteria.From is DateOnly from)
        {
            conditions.Add("booking_date >= $from");
            command.Parameters.AddWithValue("$from", from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }
        if (criteria.To is DateOnly to)
        {
            conditions.Add("booking_date <= $to");
            command.Parameters.AddWithValue("$to", to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }
        if (!string.IsNullOrWhiteSpace(criteria.Direction))
        {
            conditions.Add("direction = $direction");
            command.Parameters.AddWithValue("$direction", criteria.Direction.Trim().ToLowerInvariant());
        }
        if (!string.IsNullOrWhiteSpace(criteria.SearchText))
        {
            conditions.Add("(raw_description LIKE $search COLLATE NOCASE OR counterparty_name LIKE $search COLLATE NOCASE OR counterparty_iban LIKE $compact COLLATE NOCASE OR mandate_reference LIKE $search COLLATE NOCASE OR end_to_end_id LIKE $search COLLATE NOCASE OR bank_reference LIKE $search COLLATE NOCASE)");
            var search = criteria.SearchText.Trim();
            command.Parameters.AddWithValue("$search", $"%{search}%");
            command.Parameters.AddWithValue("$compact", $"%{search.Replace(" ", string.Empty)}%");
        }
        command.CommandText = TransactionSelect + (conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions)) + " ORDER BY booking_date DESC, id DESC;";
        var result = new List<BankTransaction>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) result.Add(ReadTransaction(reader));
        return result;
    }

    private const string StatementSelect =
        "SELECT s.id, s.bank_account_id, s.source_file_name, s.file_sha256, s.import_source, s.original_document_id, " +
        "s.period_from, s.period_to, s.statement_number, s.opening_balance, s.closing_balance, s.currency_code, s.imported_at_utc FROM bank_statements s";

    private const string TransactionSelect =
        "SELECT id, bank_account_id, booking_date, value_date, amount_decimal, currency_code, direction, raw_description, counterparty_name, counterparty_iban, mandate_reference, end_to_end_id, bank_reference, transaction_hash, is_reversal, imported_at_utc FROM bank_transactions";

    private static async Task InsertStatementAsync(SqliteConnection connection, SqliteTransaction transaction, BankStatement statement, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "INSERT INTO bank_statements (id,bank_account_id,source_file_name,file_sha256,import_source,original_document_id,period_from,period_to,statement_number,opening_balance,closing_balance,currency_code,imported_at_utc) VALUES ($id,$account,$file,$hash,$source,$doc,$from,$to,$number,$opening,$closing,$currency,$imported);";
        command.Parameters.AddWithValue("$id", statement.Id.ToString("D"));
        command.Parameters.AddWithValue("$account", statement.BankAccountId.ToString("D"));
        command.Parameters.AddWithValue("$file", statement.SourceFileName);
        command.Parameters.AddWithValue("$hash", statement.FileSha256);
        command.Parameters.AddWithValue("$source", statement.ImportSource);
        command.Parameters.AddWithValue("$doc", statement.OriginalDocumentId.ToString("D"));
        command.Parameters.AddWithValue("$from", (object?)statement.PeriodFrom?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? DBNull.Value);
        command.Parameters.AddWithValue("$to", (object?)statement.PeriodTo?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? DBNull.Value);
        command.Parameters.AddWithValue("$number", (object?)statement.StatementNumber ?? DBNull.Value);
        command.Parameters.AddWithValue("$opening", (object?)statement.OpeningBalance?.ToString("G29", CultureInfo.InvariantCulture) ?? DBNull.Value);
        command.Parameters.AddWithValue("$closing", (object?)statement.ClosingBalance?.ToString("G29", CultureInfo.InvariantCulture) ?? DBNull.Value);
        command.Parameters.AddWithValue("$currency", statement.CurrencyCode);
        command.Parameters.AddWithValue("$imported", statement.ImportedAtUtc.ToString("O"));
        await command.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    private static async Task<int?> FindTransactionIdAsync(SqliteConnection connection, SqliteTransaction transaction, string hash, CancellationToken ct)
    {
        await using var command = connection.CreateCommand(); command.Transaction = transaction;
        command.CommandText = "SELECT id FROM bank_transactions WHERE transaction_hash = $hash COLLATE NOCASE;";
        command.Parameters.AddWithValue("$hash", hash);
        var scalar = await command.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return scalar is null or DBNull ? null : Convert.ToInt32(scalar, CultureInfo.InvariantCulture);
    }

    private static async Task<int> InsertTransactionAsync(SqliteConnection connection, SqliteTransaction transaction, BankTransaction item, CancellationToken ct)
    {
        await using var command = connection.CreateCommand(); command.Transaction = transaction;
        command.CommandText = "INSERT INTO bank_transactions (bank_account_id,booking_date,value_date,amount_decimal,currency_code,direction,raw_description,counterparty_name,counterparty_iban,mandate_reference,end_to_end_id,bank_reference,transaction_hash,is_reversal,imported_at_utc) VALUES ($account,$booking,$value,$amount,$currency,$direction,$raw,$name,$iban,$mandate,$e2e,$reference,$hash,$reversal,$imported); SELECT last_insert_rowid();";
        command.Parameters.AddWithValue("$account", item.BankAccountId.ToString("D"));
        command.Parameters.AddWithValue("$booking", item.BookingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$value", (object?)item.ValueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? DBNull.Value);
        command.Parameters.AddWithValue("$amount", item.Amount.ToString("G29", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$currency", item.CurrencyCode); command.Parameters.AddWithValue("$direction", item.Direction); command.Parameters.AddWithValue("$raw", item.RawDescription);
        command.Parameters.AddWithValue("$name", (object?)item.CounterpartyName ?? DBNull.Value); command.Parameters.AddWithValue("$iban", (object?)item.CounterpartyIban ?? DBNull.Value); command.Parameters.AddWithValue("$mandate", (object?)item.MandateReference ?? DBNull.Value); command.Parameters.AddWithValue("$e2e", (object?)item.EndToEndId ?? DBNull.Value); command.Parameters.AddWithValue("$reference", (object?)item.BankReference ?? DBNull.Value);
        command.Parameters.AddWithValue("$hash", item.TransactionHash); command.Parameters.AddWithValue("$reversal", item.IsReversal ? 1 : 0); command.Parameters.AddWithValue("$imported", item.ImportedAtUtc.ToString("O"));
        return Convert.ToInt32(await command.ExecuteScalarAsync(ct).ConfigureAwait(false), CultureInfo.InvariantCulture);
    }

    private static async Task InsertStatementTransactionAsync(SqliteConnection connection, SqliteTransaction transaction, Guid statementId, int transactionId, int rowNumber, CancellationToken ct)
    {
        await using var command = connection.CreateCommand(); command.Transaction = transaction;
        command.CommandText = "INSERT INTO bank_statement_transactions (bank_statement_id,bank_transaction_id,source_row_number) VALUES ($statement,$transaction,$row);";
        command.Parameters.AddWithValue("$statement", statementId.ToString("D")); command.Parameters.AddWithValue("$transaction", transactionId); command.Parameters.AddWithValue("$row", rowNumber);
        await command.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    private static async Task<BankStatement?> GetStatementWithinTransactionAsync(SqliteConnection connection, SqliteTransaction transaction, Guid accountId, string hash, CancellationToken ct)
    {
        await using var command = connection.CreateCommand(); command.Transaction = transaction;
        command.CommandText = StatementSelect + " WHERE s.bank_account_id = $account AND s.file_sha256 = $hash COLLATE NOCASE;";
        command.Parameters.AddWithValue("$account", accountId.ToString("D")); command.Parameters.AddWithValue("$hash", hash);
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        return await reader.ReadAsync(ct).ConfigureAwait(false) ? ReadStatement(reader) : null;
    }

    private static BankStatement ReadStatement(SqliteDataReader r) => BankStatement.Restore(
        Guid.Parse(r.GetString(0)), Guid.Parse(r.GetString(1)), r.GetString(2), r.GetString(3), r.GetString(4), Guid.Parse(r.GetString(5)),
        ReadDate(r, 6), ReadDate(r, 7), ReadString(r, 8), ReadDecimal(r, 9), ReadDecimal(r, 10), r.GetString(11), DateTimeOffset.Parse(r.GetString(12), CultureInfo.InvariantCulture));

    private static BankTransaction ReadTransaction(SqliteDataReader r) => BankTransaction.Restore(
        r.GetInt32(0), Guid.Parse(r.GetString(1)), DateOnly.ParseExact(r.GetString(2), "yyyy-MM-dd", CultureInfo.InvariantCulture), ReadDate(r,3), decimal.Parse(r.GetString(4), CultureInfo.InvariantCulture), r.GetString(5), r.GetString(6), r.GetString(7), ReadString(r,8), ReadString(r,9), ReadString(r,10), ReadString(r,11), ReadString(r,12), r.GetString(13), r.GetInt32(14)==1, DateTimeOffset.Parse(r.GetString(15), CultureInfo.InvariantCulture));

    private static DateOnly? ReadDate(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : DateOnly.ParseExact(r.GetString(i), "yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string? ReadString(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);
    private static decimal? ReadDecimal(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : decimal.Parse(r.GetString(i), CultureInfo.InvariantCulture);
}
