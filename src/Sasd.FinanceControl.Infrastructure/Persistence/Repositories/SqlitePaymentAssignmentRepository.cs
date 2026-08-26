using System.Globalization;
using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.Payments;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQLite persistence for mutable payment interpretations introduced in
/// Milestone 5.
/// </summary>
/// <remarks>
/// All read queries join the assignment table onto immutable
/// <c>bank_transactions</c>. An absent assignment row is deliberately projected
/// as <see cref="PaymentResolutionStatus.Unresolved"/>, so every imported payment
/// automatically appears in the clarification queue without a batch initializer.
/// </remarks>
public sealed class SqlitePaymentAssignmentRepository : IPaymentAssignmentRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;

    /// <summary>Initializes the repository.</summary>
    public SqlitePaymentAssignmentRepository(SqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<PaymentAssignment?> GetByTransactionIdAsync(
        int bankTransactionId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT bank_transaction_id, supplier_id, category_id,
                   resolution_status, note, created_at_utc, updated_at_utc
            FROM bank_transaction_assignments
            WHERE bank_transaction_id = $transactionId;
            """;
        command.Parameters.AddWithValue("$transactionId", bankTransactionId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
            ? ReadAssignment(reader)
            : null;
    }

    /// <inheritdoc />
    public async Task UpsertAsync(
        PaymentAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO bank_transaction_assignments (
                bank_transaction_id,
                supplier_id,
                category_id,
                resolution_status,
                note,
                created_at_utc,
                updated_at_utc)
            VALUES (
                $transactionId,
                $supplierId,
                $categoryId,
                $status,
                $note,
                $createdAtUtc,
                $updatedAtUtc)
            ON CONFLICT(bank_transaction_id) DO UPDATE SET
                supplier_id = excluded.supplier_id,
                category_id = excluded.category_id,
                resolution_status = excluded.resolution_status,
                note = excluded.note,
                updated_at_utc = excluded.updated_at_utc;
            """;
        command.Parameters.AddWithValue("$transactionId", assignment.BankTransactionId);
        command.Parameters.AddWithValue(
            "$supplierId",
            assignment.SupplierId is Guid supplierId ? supplierId.ToString("D") : DBNull.Value);
        command.Parameters.AddWithValue(
            "$categoryId",
            assignment.CategoryId is Guid categoryId ? categoryId.ToString("D") : DBNull.Value);
        command.Parameters.AddWithValue("$status", ToDatabaseStatus(assignment.ResolutionStatus));
        command.Parameters.AddWithValue("$note", (object?)assignment.Note ?? DBNull.Value);
        command.Parameters.AddWithValue("$createdAtUtc", assignment.CreatedAtUtc.ToString("O"));
        command.Parameters.AddWithValue("$updatedAtUtc", assignment.UpdatedAtUtc.ToString("O"));

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<PaymentAssignmentDetails?> GetDetailsAsync(
        int bankTransactionId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = DetailsSelect + " WHERE t.id = $transactionId;";
        command.Parameters.AddWithValue("$transactionId", bankTransactionId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
            ? ReadDetails(reader)
            : null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PaymentAssignmentListItem>> SearchAsync(
        PaymentAssignmentSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();

        var conditions = new List<string>();
        if (criteria.BankAccountId is Guid accountId)
        {
            conditions.Add("t.bank_account_id = $accountId");
            command.Parameters.AddWithValue("$accountId", accountId.ToString("D"));
        }

        if (criteria.From is DateOnly from)
        {
            conditions.Add("t.booking_date >= $from");
            command.Parameters.AddWithValue("$from", from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        if (criteria.To is DateOnly to)
        {
            conditions.Add("t.booking_date <= $to");
            command.Parameters.AddWithValue("$to", to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        if (!string.IsNullOrWhiteSpace(criteria.Direction))
        {
            conditions.Add("t.direction = $direction");
            command.Parameters.AddWithValue("$direction", criteria.Direction.Trim().ToLowerInvariant());
        }

        if (criteria.ResolutionStatus is PaymentResolutionStatus status)
        {
            if (status == PaymentResolutionStatus.Unresolved)
            {
                // No row yet is semantically equivalent to an explicit
                // unresolved row. This is what makes new imports appear in the
                // work queue immediately.
                conditions.Add("(a.resolution_status IS NULL OR a.resolution_status = 'unresolved')");
            }
            else
            {
                conditions.Add("a.resolution_status = $resolutionStatus");
                command.Parameters.AddWithValue("$resolutionStatus", ToDatabaseStatus(status));
            }
        }

        if (!string.IsNullOrWhiteSpace(criteria.SearchText))
        {
            var searchText = criteria.SearchText.Trim();
            conditions.Add(
                """
                (
                    t.raw_description LIKE $search COLLATE NOCASE OR
                    t.counterparty_name LIKE $search COLLATE NOCASE OR
                    t.counterparty_iban LIKE $compactSearch COLLATE NOCASE OR
                    t.mandate_reference LIKE $search COLLATE NOCASE OR
                    t.end_to_end_id LIKE $search COLLATE NOCASE OR
                    t.bank_reference LIKE $search COLLATE NOCASE OR
                    s.supplier_name LIKE $search COLLATE NOCASE OR
                    s.supplier_number LIKE $search COLLATE NOCASE OR
                    c.name LIKE $search COLLATE NOCASE OR
                    a.note LIKE $search COLLATE NOCASE
                )
                """);
            command.Parameters.AddWithValue("$search", $"%{searchText}%");
            command.Parameters.AddWithValue(
                "$compactSearch",
                $"%{searchText.Replace(" ", string.Empty, StringComparison.Ordinal)}%");
        }

        command.CommandText = ListSelect +
            (conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions)) +
            " ORDER BY t.booking_date DESC, t.id DESC;";

        var items = new List<PaymentAssignmentListItem>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(ReadListItem(reader));
        }

        return items;
    }

    private const string ListSelect =
        """
        SELECT
            t.id,
            t.bank_account_id,
            ba.display_name,
            t.booking_date,
            t.value_date,
            t.amount_decimal,
            t.currency_code,
            t.direction,
            t.raw_description,
            t.counterparty_name,
            t.counterparty_iban,
            t.is_reversal,
            a.supplier_id,
            s.supplier_number,
            s.supplier_name,
            a.category_id,
            c.name,
            COALESCE(a.resolution_status, 'unresolved'),
            a.note,
            a.updated_at_utc
        FROM bank_transactions t
        INNER JOIN bank_accounts ba ON ba.id = t.bank_account_id
        LEFT JOIN bank_transaction_assignments a ON a.bank_transaction_id = t.id
        LEFT JOIN suppliers s ON s.id = a.supplier_id
        LEFT JOIN categories c ON c.id = a.category_id
        """;

    private const string DetailsSelect =
        """
        SELECT
            t.id,
            t.bank_account_id,
            ba.display_name,
            t.booking_date,
            t.value_date,
            t.amount_decimal,
            t.currency_code,
            t.direction,
            t.raw_description,
            t.counterparty_name,
            t.counterparty_iban,
            t.mandate_reference,
            t.end_to_end_id,
            t.bank_reference,
            t.is_reversal,
            a.supplier_id,
            s.supplier_number,
            s.supplier_name,
            a.category_id,
            c.name,
            COALESCE(a.resolution_status, 'unresolved'),
            a.note,
            a.created_at_utc,
            a.updated_at_utc
        FROM bank_transactions t
        INNER JOIN bank_accounts ba ON ba.id = t.bank_account_id
        LEFT JOIN bank_transaction_assignments a ON a.bank_transaction_id = t.id
        LEFT JOIN suppliers s ON s.id = a.supplier_id
        LEFT JOIN categories c ON c.id = a.category_id
        """;

    private static PaymentAssignment ReadAssignment(SqliteDataReader reader)
        => PaymentAssignment.Restore(
            reader.GetInt32(0),
            ReadGuid(reader, 1),
            ReadGuid(reader, 2),
            ParseStatus(reader.GetString(3)),
            ReadString(reader, 4),
            DateTimeOffset.Parse(reader.GetString(5), CultureInfo.InvariantCulture),
            DateTimeOffset.Parse(reader.GetString(6), CultureInfo.InvariantCulture));

    private static PaymentAssignmentListItem ReadListItem(SqliteDataReader reader)
        => new(
            reader.GetInt32(0),
            Guid.Parse(reader.GetString(1)),
            reader.GetString(2),
            ReadDate(reader, 3)!.Value,
            ReadDate(reader, 4),
            decimal.Parse(reader.GetString(5), CultureInfo.InvariantCulture),
            reader.GetString(6),
            reader.GetString(7),
            reader.GetString(8),
            ReadString(reader, 9),
            ReadString(reader, 10),
            reader.GetInt32(11) == 1,
            ReadGuid(reader, 12),
            ReadString(reader, 13),
            ReadString(reader, 14),
            ReadGuid(reader, 15),
            ReadString(reader, 16),
            ParseStatus(reader.GetString(17)),
            ReadString(reader, 18),
            ReadDateTimeOffset(reader, 19));

    private static PaymentAssignmentDetails ReadDetails(SqliteDataReader reader)
        => new(
            reader.GetInt32(0),
            Guid.Parse(reader.GetString(1)),
            reader.GetString(2),
            ReadDate(reader, 3)!.Value,
            ReadDate(reader, 4),
            decimal.Parse(reader.GetString(5), CultureInfo.InvariantCulture),
            reader.GetString(6),
            reader.GetString(7),
            reader.GetString(8),
            ReadString(reader, 9),
            ReadString(reader, 10),
            ReadString(reader, 11),
            ReadString(reader, 12),
            ReadString(reader, 13),
            reader.GetInt32(14) == 1,
            ReadGuid(reader, 15),
            ReadString(reader, 16),
            ReadString(reader, 17),
            ReadGuid(reader, 18),
            ReadString(reader, 19),
            ParseStatus(reader.GetString(20)),
            ReadString(reader, 21),
            ReadDateTimeOffset(reader, 22),
            ReadDateTimeOffset(reader, 23));

    private static DateOnly? ReadDate(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal)
            ? null
            : DateOnly.ParseExact(reader.GetString(ordinal), "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static Guid? ReadGuid(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : Guid.Parse(reader.GetString(ordinal));

    private static string? ReadString(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static DateTimeOffset? ReadDateTimeOffset(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal)
            ? null
            : DateTimeOffset.Parse(reader.GetString(ordinal), CultureInfo.InvariantCulture);

    private static PaymentResolutionStatus ParseStatus(string value)
        => value switch
        {
            "unresolved" => PaymentResolutionStatus.Unresolved,
            "resolved" => PaymentResolutionStatus.Resolved,
            "ignored" => PaymentResolutionStatus.Ignored,
            _ => throw new InvalidDataException($"Unknown payment resolution status '{value}'."),
        };

    private static string ToDatabaseStatus(PaymentResolutionStatus status)
        => status switch
        {
            PaymentResolutionStatus.Unresolved => "unresolved",
            PaymentResolutionStatus.Resolved => "resolved",
            PaymentResolutionStatus.Ignored => "ignored",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown payment resolution status."),
        };
}
