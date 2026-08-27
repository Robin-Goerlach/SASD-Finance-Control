using System.Globalization;
using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Reconciliation;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQLite persistence for payment reconciliation and invoice-line cost allocations.
/// </summary>
public sealed class SqliteReconciliationRepository : IReconciliationRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;

    /// <summary>Initializes the repository.</summary>
    public SqliteReconciliationRepository(SqliteConnectionFactory connectionFactory)
        => _connectionFactory = connectionFactory;

    public Task AddInvoicePaymentAllocationAsync(InvoicePaymentAllocation allocation, CancellationToken cancellationToken = default)
        => InsertInvoicePaymentAllocationAsync(allocation, cancellationToken);

    public async Task UpdateInvoicePaymentAllocationAsync(InvoicePaymentAllocation allocation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(allocation);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE invoice_payment_allocations
            SET is_voided = $voided, voided_at_utc = $voidedAt, void_reason = $reason
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", allocation.Id.ToString("D"));
        command.Parameters.AddWithValue("$voided", allocation.IsVoided ? 1 : 0);
        AddNullable(command, "$voidedAt", allocation.VoidedAtUtc?.ToString("O", CultureInfo.InvariantCulture));
        AddNullable(command, "$reason", allocation.VoidReason);
        if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
        {
            throw new MasterDataNotFoundException("Die Zahlungszuordnung wurde beim Speichern nicht gefunden.");
        }
    }

    public async Task<InvoicePaymentAllocation?> GetInvoicePaymentAllocationAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = InvoicePaymentSelect + " WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id.ToString("D"));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadInvoicePayment(reader) : null;
    }

    public async Task<IReadOnlyList<InvoicePaymentAllocation>> GetInvoicePaymentAllocationsAsync(Guid invoiceId, bool includeVoided, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = InvoicePaymentSelect + " WHERE invoice_id = $invoiceId" + (includeVoided ? string.Empty : " AND is_voided = 0") + " ORDER BY created_at_utc;";
        command.Parameters.AddWithValue("$invoiceId", invoiceId.ToString("D"));
        var result = new List<InvoicePaymentAllocation>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) result.Add(ReadInvoicePayment(reader));
        return result;
    }

    public async Task<decimal> GetActiveInvoiceAllocationTotalForTransactionAsync(int bankTransactionId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT amount_decimal FROM invoice_payment_allocations WHERE bank_transaction_id = $transactionId AND is_voided = 0;";
        command.Parameters.AddWithValue("$transactionId", bankTransactionId);
        decimal total = 0m;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) total += decimal.Parse(reader.GetString(0), CultureInfo.InvariantCulture);
        return decimal.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    public async Task AddContractPaymentMatchAsync(ContractPaymentMatch match, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(match);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO contract_payment_matches (
                id, contract_id, bank_transaction_id, note, created_at_utc,
                is_voided, voided_at_utc, void_reason)
            VALUES ($id, $contractId, $transactionId, $note, $created, 0, NULL, NULL);
            """;
        command.Parameters.AddWithValue("$id", match.Id.ToString("D"));
        command.Parameters.AddWithValue("$contractId", match.ContractId.ToString("D"));
        command.Parameters.AddWithValue("$transactionId", match.BankTransactionId);
        AddNullable(command, "$note", match.Note);
        command.Parameters.AddWithValue("$created", match.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture));
        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new DuplicateMasterDataException("Diese Banktransaktion ist bereits aktiv mit dem Vertrag verknüpft.", exception);
        }
    }

    public async Task UpdateContractPaymentMatchAsync(ContractPaymentMatch match, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(match);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE contract_payment_matches SET is_voided = $voided, voided_at_utc = $voidedAt, void_reason = $reason WHERE id = $id;";
        command.Parameters.AddWithValue("$id", match.Id.ToString("D"));
        command.Parameters.AddWithValue("$voided", match.IsVoided ? 1 : 0);
        AddNullable(command, "$voidedAt", match.VoidedAtUtc?.ToString("O", CultureInfo.InvariantCulture));
        AddNullable(command, "$reason", match.VoidReason);
        if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
        {
            throw new MasterDataNotFoundException("Die Vertrags-Zahlungsverknüpfung wurde beim Speichern nicht gefunden.");
        }
    }

    public async Task<ContractPaymentMatch?> GetContractPaymentMatchAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ContractMatchSelect + " WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id.ToString("D"));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadContractMatch(reader) : null;
    }

    public async Task<IReadOnlyList<ContractPaymentMatch>> GetContractPaymentMatchesAsync(Guid contractId, bool includeVoided, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ContractMatchSelect + " WHERE contract_id = $contractId" + (includeVoided ? string.Empty : " AND is_voided = 0") + " ORDER BY created_at_utc;";
        command.Parameters.AddWithValue("$contractId", contractId.ToString("D"));
        var result = new List<ContractPaymentMatch>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) result.Add(ReadContractMatch(reader));
        return result;
    }

    public async Task<bool> ActiveContractMatchExistsAsync(Guid contractId, int bankTransactionId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM contract_payment_matches WHERE contract_id = $contractId AND bank_transaction_id = $transactionId AND is_voided = 0);";
        command.Parameters.AddWithValue("$contractId", contractId.ToString("D"));
        command.Parameters.AddWithValue("$transactionId", bankTransactionId);
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture) == 1L;
    }

    public async Task AddInvoiceLineCostAllocationAsync(InvoiceLineCostAllocation allocation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(allocation);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO invoice_line_cost_allocations (
                id, invoice_line_id, project_id, cost_center_id, net_amount_decimal,
                note, created_at_utc, is_voided, voided_at_utc, void_reason)
            VALUES ($id, $lineId, $projectId, $costCenterId, $amount, $note, $created, 0, NULL, NULL);
            """;
        command.Parameters.AddWithValue("$id", allocation.Id.ToString("D"));
        command.Parameters.AddWithValue("$lineId", allocation.InvoiceLineId.ToString("D"));
        AddNullable(command, "$projectId", allocation.ProjectId?.ToString("D"));
        AddNullable(command, "$costCenterId", allocation.CostCenterId?.ToString("D"));
        command.Parameters.AddWithValue("$amount", allocation.NetAmount.ToString("G29", CultureInfo.InvariantCulture));
        AddNullable(command, "$note", allocation.Note);
        command.Parameters.AddWithValue("$created", allocation.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture));
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task UpdateInvoiceLineCostAllocationAsync(InvoiceLineCostAllocation allocation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(allocation);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE invoice_line_cost_allocations SET is_voided = $voided, voided_at_utc = $voidedAt, void_reason = $reason WHERE id = $id;";
        command.Parameters.AddWithValue("$id", allocation.Id.ToString("D"));
        command.Parameters.AddWithValue("$voided", allocation.IsVoided ? 1 : 0);
        AddNullable(command, "$voidedAt", allocation.VoidedAtUtc?.ToString("O", CultureInfo.InvariantCulture));
        AddNullable(command, "$reason", allocation.VoidReason);
        if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
        {
            throw new MasterDataNotFoundException("Die Kostenallokation wurde beim Speichern nicht gefunden.");
        }
    }

    public async Task<InvoiceLineCostAllocation?> GetInvoiceLineCostAllocationAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = CostAllocationSelect + " WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id.ToString("D"));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadCostAllocation(reader) : null;
    }

    public async Task<IReadOnlyList<InvoiceLineCostAllocation>> GetInvoiceLineCostAllocationsAsync(Guid invoiceLineId, bool includeVoided, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = CostAllocationSelect + " WHERE invoice_line_id = $lineId" + (includeVoided ? string.Empty : " AND is_voided = 0") + " ORDER BY created_at_utc;";
        command.Parameters.AddWithValue("$lineId", invoiceLineId.ToString("D"));
        var result = new List<InvoiceLineCostAllocation>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) result.Add(ReadCostAllocation(reader));
        return result;
    }

    private async Task InsertInvoicePaymentAllocationAsync(InvoicePaymentAllocation allocation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(allocation);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO invoice_payment_allocations (
                id, invoice_id, bank_transaction_id, amount_decimal, note,
                created_at_utc, is_voided, voided_at_utc, void_reason)
            VALUES ($id, $invoiceId, $transactionId, $amount, $note, $created, 0, NULL, NULL);
            """;
        command.Parameters.AddWithValue("$id", allocation.Id.ToString("D"));
        command.Parameters.AddWithValue("$invoiceId", allocation.InvoiceId.ToString("D"));
        command.Parameters.AddWithValue("$transactionId", allocation.BankTransactionId);
        command.Parameters.AddWithValue("$amount", allocation.Amount.ToString("G29", CultureInfo.InvariantCulture));
        AddNullable(command, "$note", allocation.Note);
        command.Parameters.AddWithValue("$created", allocation.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture));
        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new DuplicateMasterDataException("Diese Banktransaktion ist bereits aktiv derselben Rechnung zugeordnet.", exception);
        }
    }

    private const string InvoicePaymentSelect =
        "SELECT id, invoice_id, bank_transaction_id, amount_decimal, note, created_at_utc, is_voided, voided_at_utc, void_reason FROM invoice_payment_allocations";
    private const string ContractMatchSelect =
        "SELECT id, contract_id, bank_transaction_id, note, created_at_utc, is_voided, voided_at_utc, void_reason FROM contract_payment_matches";
    private const string CostAllocationSelect =
        "SELECT id, invoice_line_id, project_id, cost_center_id, net_amount_decimal, note, created_at_utc, is_voided, voided_at_utc, void_reason FROM invoice_line_cost_allocations";

    private static InvoicePaymentAllocation ReadInvoicePayment(SqliteDataReader reader)
        => InvoicePaymentAllocation.Restore(
            Guid.Parse(reader.GetString(0)),
            Guid.Parse(reader.GetString(1)),
            reader.GetInt32(2),
            decimal.Parse(reader.GetString(3), CultureInfo.InvariantCulture),
            ReadString(reader, 4),
            DateTimeOffset.Parse(reader.GetString(5), CultureInfo.InvariantCulture),
            reader.GetInt32(6) == 1,
            ReadDateTimeOffset(reader, 7),
            ReadString(reader, 8));

    private static ContractPaymentMatch ReadContractMatch(SqliteDataReader reader)
        => ContractPaymentMatch.Restore(
            Guid.Parse(reader.GetString(0)),
            Guid.Parse(reader.GetString(1)),
            reader.GetInt32(2),
            ReadString(reader, 3),
            DateTimeOffset.Parse(reader.GetString(4), CultureInfo.InvariantCulture),
            reader.GetInt32(5) == 1,
            ReadDateTimeOffset(reader, 6),
            ReadString(reader, 7));

    private static InvoiceLineCostAllocation ReadCostAllocation(SqliteDataReader reader)
        => InvoiceLineCostAllocation.Restore(
            Guid.Parse(reader.GetString(0)),
            Guid.Parse(reader.GetString(1)),
            ReadGuid(reader, 2),
            ReadGuid(reader, 3),
            decimal.Parse(reader.GetString(4), CultureInfo.InvariantCulture),
            ReadString(reader, 5),
            DateTimeOffset.Parse(reader.GetString(6), CultureInfo.InvariantCulture),
            reader.GetInt32(7) == 1,
            ReadDateTimeOffset(reader, 8),
            ReadString(reader, 9));

    private static string? ReadString(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static Guid? ReadGuid(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : Guid.Parse(reader.GetString(ordinal));

    private static DateTimeOffset? ReadDateTimeOffset(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal)
            ? null
            : DateTimeOffset.Parse(reader.GetString(ordinal), CultureInfo.InvariantCulture);

    private static void AddNullable(SqliteCommand command, string name, object? value)
        => command.Parameters.AddWithValue(name, value ?? DBNull.Value);
}
