using System.Globalization;
using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Invoices;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Persistence.Repositories;

/// <summary>SQLite persistence for incoming invoices and their stable line items.</summary>
public sealed class SqliteInvoiceRepository : IInvoiceRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the repository.</summary>
    public SqliteInvoiceRepository(
        SqliteConnectionFactory connectionFactory,
        IApplicationClock clock)
    {
        _connectionFactory = connectionFactory;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<string> ReserveNextInvoiceNumberAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO number_sequences (sequence_name, current_value)
            VALUES ('invoice', 1)
            ON CONFLICT(sequence_name)
            DO UPDATE SET current_value = current_value + 1
            RETURNING current_value;
            """;

        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        var sequence = Convert.ToInt64(scalar, CultureInfo.InvariantCulture);
        return $"INV-{sequence:000000}";
    }

    /// <inheritdoc />
    public async Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        using var transaction = connection.BeginTransaction();

        try
        {
            var now = _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            await InsertHeaderAsync(connection, transaction, invoice, now, cancellationToken).ConfigureAwait(false);
            foreach (var line in invoice.Lines)
            {
                await InsertLineAsync(connection, transaction, invoice.Id, line, cancellationToken).ConfigureAwait(false);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            await SafeRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw new DuplicateMasterDataException(
                "Die Rechnung verletzt eine Eindeutigkeits- oder Datenregel. Prüfe insbesondere Lieferant und Rechnungsnummer.",
                exception);
        }
        catch
        {
            await SafeRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(Invoice invoice, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        using var transaction = connection.BeginTransaction();

        try
        {
            await using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText =
                    """
                    UPDATE invoices
                    SET supplier_id = $supplierId,
                        external_invoice_number = $externalInvoiceNumber,
                        invoice_date = $invoiceDate,
                        due_date = $dueDate,
                        service_period_from = $serviceFrom,
                        service_period_to = $serviceTo,
                        status = $status,
                        currency_code = $currency,
                        notes = $notes,
                        updated_at_utc = $updatedAt
                    WHERE id = $id;
                    """;
                AddHeaderParameters(command, invoice);
                command.Parameters.AddWithValue("$updatedAt", _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture));
                var affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                if (affected != 1)
                {
                    throw new MasterDataNotFoundException("Die Rechnung wurde beim Speichern nicht gefunden.");
                }
            }

            var existingIds = await LoadLineIdsAsync(connection, transaction, invoice.Id, cancellationToken)
                .ConfigureAwait(false);
            var currentIds = invoice.Lines.Select(line => line.Id).ToHashSet();

            // Remove deleted lines first. Otherwise a remaining line that moves
            // from position 3 to position 2 would temporarily collide with the
            // deleted line that still owns position 2.
            foreach (var removedId in existingIds.Except(currentIds))
            {
                await using var delete = connection.CreateCommand();
                delete.Transaction = transaction;
                delete.CommandText = "DELETE FROM invoice_lines WHERE id = $id AND invoice_id = $invoiceId;";
                delete.Parameters.AddWithValue("$id", removedId.ToString("D"));
                delete.Parameters.AddWithValue("$invoiceId", invoice.Id.ToString("D"));
                await delete.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            // Existing line positions are moved to a temporary high range before
            // final updates. This also makes a future line-reorder UI safe: two
            // existing rows can swap positions without violating the unique
            // (invoice_id, position) constraint halfway through the transaction.
            var retainedIds = invoice.Lines
                .Where(line => existingIds.Contains(line.Id))
                .Select(line => line.Id)
                .ToArray();
            await MoveExistingLinesToTemporaryPositionsAsync(
                connection,
                transaction,
                invoice.Id,
                retainedIds,
                cancellationToken).ConfigureAwait(false);

            foreach (var line in invoice.Lines)
            {
                if (existingIds.Contains(line.Id))
                {
                    await UpdateLineAsync(connection, transaction, line, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    await InsertLineAsync(connection, transaction, invoice.Id, line, cancellationToken).ConfigureAwait(false);
                }
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            await SafeRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw new DuplicateMasterDataException(
                "Die Rechnung verletzt eine Eindeutigkeits- oder Datenregel. Prüfe insbesondere Lieferant und Rechnungsnummer.",
                exception);
        }
        catch
        {
            await SafeRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        var header = await GetHeaderAsync(connection, id, cancellationToken).ConfigureAwait(false);
        if (header is null)
        {
            return null;
        }

        var lines = await LoadLinesAsync(connection, id, cancellationToken).ConfigureAwait(false);
        return Restore(header, lines);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Invoice>> SearchAsync(
        InvoiceSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var conditions = new List<string>();

        if (!criteria.IncludeCancelled)
        {
            conditions.Add("status <> 'cancelled'");
        }

        if (criteria.SupplierId is Guid supplierId)
        {
            conditions.Add("supplier_id = $supplierId");
            command.Parameters.AddWithValue("$supplierId", supplierId.ToString("D"));
        }

        if (criteria.Status is InvoiceStatus status)
        {
            conditions.Add("status = $status");
            command.Parameters.AddWithValue("$status", ToDatabaseStatus(status));
        }

        if (!string.IsNullOrWhiteSpace(criteria.SearchText))
        {
            conditions.Add(
                "(invoice_number LIKE $search COLLATE NOCASE " +
                "OR external_invoice_number LIKE $search COLLATE NOCASE " +
                "OR notes LIKE $search COLLATE NOCASE " +
                "OR EXISTS (SELECT 1 FROM invoice_lines l WHERE l.invoice_id = invoices.id AND l.description LIKE $search COLLATE NOCASE))");
            command.Parameters.AddWithValue("$search", $"%{criteria.SearchText.Trim()}%");
        }

        command.CommandText = InvoiceHeaderSelect
            + (conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions))
            + " ORDER BY invoice_date DESC, invoice_number DESC;";

        var headers = new List<InvoiceHeader>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                headers.Add(ReadHeader(reader));
            }
        }

        var result = new List<Invoice>(headers.Count);
        foreach (var header in headers)
        {
            var lines = await LoadLinesAsync(connection, header.Id, cancellationToken).ConfigureAwait(false);
            result.Add(Restore(header, lines));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<bool> ExternalInvoiceNumberExistsAsync(
        Guid supplierId,
        string externalInvoiceNumber,
        Guid? excludingInvoiceId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT 1
            FROM invoices
            WHERE supplier_id = $supplierId
              AND external_invoice_number = $externalNumber COLLATE NOCASE
              AND ($excludeId IS NULL OR id <> $excludeId)
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$supplierId", supplierId.ToString("D"));
        command.Parameters.AddWithValue("$externalNumber", externalInvoiceNumber.Trim());
        command.Parameters.AddWithValue(
            "$excludeId",
            excludingInvoiceId is Guid id ? id.ToString("D") : DBNull.Value);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null;
    }

    private const string InvoiceHeaderSelect =
        "SELECT id, invoice_number, supplier_id, external_invoice_number, invoice_date, due_date, " +
        "service_period_from, service_period_to, status, currency_code, notes FROM invoices";

    private static async Task InsertHeaderAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Invoice invoice,
        string now,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            INSERT INTO invoices (
                id, invoice_number, supplier_id, external_invoice_number,
                invoice_date, due_date, service_period_from, service_period_to,
                status, currency_code, notes, created_at_utc, updated_at_utc)
            VALUES (
                $id, $invoiceNumber, $supplierId, $externalInvoiceNumber,
                $invoiceDate, $dueDate, $serviceFrom, $serviceTo,
                $status, $currency, $notes, $createdAt, $updatedAt);
            """;
        AddHeaderParameters(command, invoice);
        command.Parameters.AddWithValue("$createdAt", now);
        command.Parameters.AddWithValue("$updatedAt", now);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static void AddHeaderParameters(SqliteCommand command, Invoice invoice)
    {
        command.Parameters.AddWithValue("$id", invoice.Id.ToString("D"));
        command.Parameters.AddWithValue("$invoiceNumber", invoice.InvoiceNumber);
        command.Parameters.AddWithValue("$supplierId", invoice.SupplierId.ToString("D"));
        AddNullable(command, "$externalInvoiceNumber", invoice.ExternalInvoiceNumber);
        command.Parameters.AddWithValue("$invoiceDate", FormatDate(invoice.InvoiceDate));
        AddNullable(command, "$dueDate", invoice.DueDate is DateOnly due ? FormatDate(due) : null);
        AddNullable(command, "$serviceFrom", invoice.ServicePeriodFrom is DateOnly from ? FormatDate(from) : null);
        AddNullable(command, "$serviceTo", invoice.ServicePeriodTo is DateOnly to ? FormatDate(to) : null);
        command.Parameters.AddWithValue("$status", ToDatabaseStatus(invoice.Status));
        command.Parameters.AddWithValue("$currency", invoice.CurrencyCode);
        AddNullable(command, "$notes", invoice.Notes);
    }

    private static async Task InsertLineAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid invoiceId,
        InvoiceLine line,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            INSERT INTO invoice_lines (
                id, invoice_id, position, description, quantity_decimal, unit,
                unit_price_net_decimal, tax_rate_percent_decimal,
                net_amount_decimal, tax_amount_decimal, gross_amount_decimal)
            VALUES (
                $id, $invoiceId, $position, $description, $quantity, $unit,
                $unitPrice, $taxRate, $net, $tax, $gross);
            """;
        AddLineParameters(command, invoiceId, line);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task UpdateLineAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        InvoiceLine line,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            UPDATE invoice_lines
            SET position = $position,
                description = $description,
                quantity_decimal = $quantity,
                unit = $unit,
                unit_price_net_decimal = $unitPrice,
                tax_rate_percent_decimal = $taxRate,
                net_amount_decimal = $net,
                tax_amount_decimal = $tax,
                gross_amount_decimal = $gross
            WHERE id = $id;
            """;
        AddLineParameters(command, null, line);
        var affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        if (affected != 1)
        {
            throw new MasterDataNotFoundException("Eine Rechnungsposition wurde beim Speichern nicht gefunden.");
        }
    }

    private static void AddLineParameters(SqliteCommand command, Guid? invoiceId, InvoiceLine line)
    {
        command.Parameters.AddWithValue("$id", line.Id.ToString("D"));
        if (invoiceId is Guid id)
        {
            command.Parameters.AddWithValue("$invoiceId", id.ToString("D"));
        }
        command.Parameters.AddWithValue("$position", line.Position);
        command.Parameters.AddWithValue("$description", line.Description);
        command.Parameters.AddWithValue("$quantity", line.Quantity.ToString("G29", CultureInfo.InvariantCulture));
        AddNullable(command, "$unit", line.Unit);
        command.Parameters.AddWithValue("$unitPrice", line.UnitPriceNet.ToString("G29", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$taxRate", line.TaxRatePercent.ToString("G29", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$net", line.NetAmount.ToString("G29", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$tax", line.TaxAmount.ToString("G29", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$gross", line.GrossAmount.ToString("G29", CultureInfo.InvariantCulture));
    }

    private static async Task MoveExistingLinesToTemporaryPositionsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid invoiceId,
        IReadOnlyList<Guid> lineIds,
        CancellationToken cancellationToken)
    {
        for (var index = 0; index < lineIds.Count; index++)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText =
                "UPDATE invoice_lines SET position = $position WHERE id = $id AND invoice_id = $invoiceId;";
            command.Parameters.AddWithValue("$position", 9_000_000_000L + index);
            command.Parameters.AddWithValue("$id", lineIds[index].ToString("D"));
            command.Parameters.AddWithValue("$invoiceId", invoiceId.ToString("D"));
            var affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (affected != 1)
            {
                throw new MasterDataNotFoundException(
                    "Eine Rechnungsposition wurde beim Vorbereiten der Positionsänderung nicht gefunden.");
            }
        }
    }

    private static async Task<HashSet<Guid>> LoadLineIdsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid invoiceId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT id FROM invoice_lines WHERE invoice_id = $invoiceId;";
        command.Parameters.AddWithValue("$invoiceId", invoiceId.ToString("D"));
        var result = new HashSet<Guid>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            result.Add(Guid.Parse(reader.GetString(0)));
        }
        return result;
    }

    private static async Task<InvoiceHeader?> GetHeaderAsync(
        SqliteConnection connection,
        Guid invoiceId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = InvoiceHeaderSelect + " WHERE id = $id;";
        command.Parameters.AddWithValue("$id", invoiceId.ToString("D"));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadHeader(reader) : null;
    }

    private static async Task<IReadOnlyList<InvoiceLine>> LoadLinesAsync(
        SqliteConnection connection,
        Guid invoiceId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT id, position, description, quantity_decimal, unit,
                   unit_price_net_decimal, tax_rate_percent_decimal
            FROM invoice_lines
            WHERE invoice_id = $invoiceId
            ORDER BY position;
            """;
        command.Parameters.AddWithValue("$invoiceId", invoiceId.ToString("D"));
        var result = new List<InvoiceLine>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            result.Add(InvoiceLine.Restore(
                Guid.Parse(reader.GetString(0)),
                reader.GetInt32(1),
                reader.GetString(2),
                decimal.Parse(reader.GetString(3), CultureInfo.InvariantCulture),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                decimal.Parse(reader.GetString(5), CultureInfo.InvariantCulture),
                decimal.Parse(reader.GetString(6), CultureInfo.InvariantCulture)));
        }
        return result;
    }

    private static InvoiceHeader ReadHeader(SqliteDataReader reader)
        => new(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            Guid.Parse(reader.GetString(2)),
            ReadNullableString(reader, 3),
            ReadDate(reader, 4)!.Value,
            ReadDate(reader, 5),
            ReadDate(reader, 6),
            ReadDate(reader, 7),
            ParseStatus(reader.GetString(8)),
            reader.GetString(9),
            ReadNullableString(reader, 10));

    private static Invoice Restore(InvoiceHeader header, IReadOnlyCollection<InvoiceLine> lines)
        => Invoice.Restore(
            header.Id,
            header.InvoiceNumber,
            header.SupplierId,
            header.ExternalInvoiceNumber,
            header.InvoiceDate,
            header.DueDate,
            header.ServicePeriodFrom,
            header.ServicePeriodTo,
            header.Status,
            header.CurrencyCode,
            header.Notes,
            lines);

    private static string ToDatabaseStatus(InvoiceStatus status)
        => status switch
        {
            InvoiceStatus.Draft => "draft",
            InvoiceStatus.Open => "open",
            InvoiceStatus.Disputed => "disputed",
            InvoiceStatus.Cancelled => "cancelled",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown invoice status."),
        };

    private static InvoiceStatus ParseStatus(string value)
        => value switch
        {
            "draft" => InvoiceStatus.Draft,
            "open" => InvoiceStatus.Open,
            "disputed" => InvoiceStatus.Disputed,
            "cancelled" => InvoiceStatus.Cancelled,
            _ => throw new InvalidDataException($"Unknown invoice status '{value}'."),
        };

    private static DateOnly? ReadDate(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal)
            ? null
            : DateOnly.ParseExact(reader.GetString(ordinal), "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? ReadNullableString(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static string FormatDate(DateOnly value)
        => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static void AddNullable(SqliteCommand command, string name, string? value)
        => command.Parameters.AddWithValue(name, (object?)value ?? DBNull.Value);

    private static async Task SafeRollbackAsync(SqliteTransaction transaction, CancellationToken cancellationToken)
    {
        try
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
            // The transaction may already have been rolled back by SQLite after
            // a constraint failure. Preserve the original exception instead.
        }
    }

    private sealed record InvoiceHeader(
        Guid Id,
        string InvoiceNumber,
        Guid SupplierId,
        string? ExternalInvoiceNumber,
        DateOnly InvoiceDate,
        DateOnly? DueDate,
        DateOnly? ServicePeriodFrom,
        DateOnly? ServicePeriodTo,
        InvoiceStatus Status,
        string CurrencyCode,
        string? Notes);
}
