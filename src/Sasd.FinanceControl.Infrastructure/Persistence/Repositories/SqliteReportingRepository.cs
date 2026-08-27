using System.Globalization;
using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.Reports;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQLite read model for Milestone 10 reports and monthly control.
/// </summary>
/// <remarks>
/// Money is stored as invariant decimal text throughout Finance Control. This
/// repository therefore reads each monetary value as <see cref="decimal"/> and
/// performs grouping in .NET. It intentionally avoids SQLite <c>SUM()</c> over
/// text/REAL conversions, which could otherwise introduce binary floating-point
/// rounding into financial reports.
/// </remarks>
public sealed class SqliteReportingRepository : IReportingRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;

    /// <summary>Initializes the read-only reporting repository.</summary>
    public SqliteReportingRepository(SqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CashFlowSummary>> GetCashFlowAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default)
    {
        ValidatePeriod(period);
        await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT currency_code, amount_decimal, direction
            FROM bank_transactions
            WHERE booking_date >= $from AND booking_date <= $to
            ORDER BY currency_code, booking_date, id;
            """;
        AddPeriodParameters(command, period);

        var groups = new Dictionary<string, CashAccumulator>(StringComparer.OrdinalIgnoreCase);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var currency = NormalizeCurrency(reader.GetString(0));
            var amount = ReadDecimal(reader, 1);
            var direction = reader.GetString(2);
            if (!groups.TryGetValue(currency, out var accumulator))
            {
                accumulator = new CashAccumulator();
                groups.Add(currency, accumulator);
            }

            accumulator.TransactionCount++;
            if (string.Equals(direction, "debit", StringComparison.OrdinalIgnoreCase))
            {
                accumulator.Outflow += Math.Abs(amount);
            }
            else
            {
                accumulator.Inflow += Math.Abs(amount);
            }

            // Amounts imported by Banking are signed. Summing the exact decimal
            // values preserves the bank statement's cash-flow semantics.
            accumulator.NetAmount += amount;
        }

        return groups
            .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .Select(pair => new CashFlowSummary(
                pair.Key,
                pair.Value.TransactionCount,
                pair.Value.Inflow,
                pair.Value.Outflow,
                pair.Value.NetAmount))
            .ToArray();
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<CostBreakdownRow>> GetSupplierCostsAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default)
        => GetAssignedBankDebitCostsAsync(
            period,
            "a.supplier_id",
            "s.supplier_number",
            "s.supplier_name",
            "LEFT JOIN suppliers s ON s.id = a.supplier_id",
            "a.supplier_id IS NOT NULL",
            cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<CostBreakdownRow>> GetCategoryCostsAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default)
        => GetAssignedBankDebitCostsAsync(
            period,
            "a.category_id",
            "c.id",
            "c.name",
            "LEFT JOIN categories c ON c.id = a.category_id",
            "a.category_id IS NOT NULL",
            cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<CostBreakdownRow>> GetProjectCostsAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default)
        => GetInvoiceAllocationCostsAsync(
            period,
            "a.project_id",
            "p.project_number",
            "p.name",
            "JOIN projects p ON p.id = a.project_id",
            "a.project_id IS NOT NULL",
            cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<CostBreakdownRow>> GetCostCenterCostsAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default)
        => GetInvoiceAllocationCostsAsync(
            period,
            "a.cost_center_id",
            "cc.code",
            "cc.name",
            "JOIN cost_centers cc ON cc.id = a.cost_center_id",
            "a.cost_center_id IS NOT NULL",
            cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<OpenInvoiceReportRow>> GetOpenInvoicesAsync(
        DateOnly asOf,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
        var invoices = new Dictionary<Guid, InvoiceAccumulator>();

        await using (var command = connection.CreateCommand())
        {
            command.CommandText =
                """
                SELECT i.id, i.invoice_number, s.supplier_number, s.supplier_name,
                       i.external_invoice_number, i.invoice_date, i.due_date,
                       i.status, i.currency_code, l.gross_amount_decimal
                FROM invoices i
                JOIN suppliers s ON s.id = i.supplier_id
                LEFT JOIN invoice_lines l ON l.invoice_id = i.id
                WHERE i.invoice_date <= $asOf
                  AND i.status IN ('open', 'disputed')
                ORDER BY i.invoice_date, i.invoice_number, l.position;
                """;
            command.Parameters.AddWithValue("$asOf", ToDbDate(asOf));

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var id = Guid.Parse(reader.GetString(0));
                if (!invoices.TryGetValue(id, out var invoice))
                {
                    invoice = new InvoiceAccumulator(
                        id,
                        reader.GetString(1),
                        $"{reader.GetString(2)} – {reader.GetString(3)}",
                        ReadNullableString(reader, 4),
                        ReadDate(reader, 5),
                        ReadNullableDate(reader, 6),
                        ParseInvoiceStatus(reader.GetString(7)),
                        NormalizeCurrency(reader.GetString(8)));
                    invoices.Add(id, invoice);
                }

                if (!reader.IsDBNull(9))
                {
                    invoice.GrossAmount += ReadDecimal(reader, 9);
                }
            }
        }

        if (invoices.Count == 0)
        {
            return Array.Empty<OpenInvoiceReportRow>();
        }

        // Payment status is derived from active allocations to bank movements
        // booked no later than the report cutoff. The payment relation is mutable
        // only through append/void history; the bank movement itself stays immutable.
        await using (var command = connection.CreateCommand())
        {
            command.CommandText =
                """
                SELECT a.invoice_id, a.amount_decimal
                FROM invoice_payment_allocations a
                JOIN bank_transactions t ON t.id = a.bank_transaction_id
                WHERE a.is_voided = 0
                  AND t.booking_date <= $asOf
                ORDER BY a.invoice_id, a.created_at_utc;
                """;
            command.Parameters.AddWithValue("$asOf", ToDbDate(asOf));

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var invoiceId = Guid.Parse(reader.GetString(0));
                if (invoices.TryGetValue(invoiceId, out var invoice))
                {
                    invoice.PaidAmount += ReadDecimal(reader, 1);
                }
            }
        }

        return invoices.Values
            .Select(invoice =>
            {
                var outstanding = Math.Max(0m, invoice.GrossAmount - invoice.PaidAmount);
                return new OpenInvoiceReportRow(
                    invoice.Id,
                    invoice.InvoiceNumber,
                    invoice.SupplierDisplayName,
                    invoice.ExternalInvoiceNumber,
                    invoice.InvoiceDate,
                    invoice.DueDate,
                    invoice.Status,
                    invoice.CurrencyCode,
                    invoice.GrossAmount,
                    invoice.PaidAmount,
                    outstanding,
                    invoice.DueDate is DateOnly dueDate && dueDate < asOf && outstanding > 0m);
            })
            .Where(item => item.OutstandingAmount > 0m)
            .OrderByDescending(item => item.IsOverdue)
            .ThenBy(item => item.DueDate ?? DateOnly.MaxValue)
            .ThenBy(item => item.InvoiceNumber, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<UnresolvedBankTransactionReportRow>> GetUnresolvedTransactionsAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default)
    {
        ValidatePeriod(period);
        await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT t.id, t.booking_date, ba.display_name, t.currency_code,
                   t.amount_decimal, t.direction, t.counterparty_name, t.raw_description
            FROM bank_transactions t
            JOIN bank_accounts ba ON ba.id = t.bank_account_id
            LEFT JOIN bank_transaction_assignments a ON a.bank_transaction_id = t.id
            WHERE t.booking_date >= $from AND t.booking_date <= $to
              AND (a.resolution_status IS NULL OR a.resolution_status = 'unresolved')
            ORDER BY t.booking_date, t.id;
            """;
        AddPeriodParameters(command, period);

        var result = new List<UnresolvedBankTransactionReportRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            result.Add(new UnresolvedBankTransactionReportRow(
                reader.GetInt32(0),
                ReadDate(reader, 1),
                reader.GetString(2),
                NormalizeCurrency(reader.GetString(3)),
                ReadDecimal(reader, 4),
                reader.GetString(5),
                ReadNullableString(reader, 6),
                reader.GetString(7)));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ContractDeadlineReportRow>> GetContractDeadlinesAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default)
    {
        ValidatePeriod(period);
        await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT c.id, c.contract_number, s.supplier_number, s.supplier_name,
                   c.title, c.next_cancellation_deadline, c.status
            FROM contracts c
            JOIN suppliers s ON s.id = c.supplier_id
            WHERE c.next_cancellation_deadline >= $from
              AND c.next_cancellation_deadline <= $to
              AND c.status IN ('active', 'notice_given')
            ORDER BY c.next_cancellation_deadline, c.contract_number;
            """;
        AddPeriodParameters(command, period);

        var result = new List<ContractDeadlineReportRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var deadline = ReadDate(reader, 5);
            result.Add(new ContractDeadlineReportRow(
                Guid.Parse(reader.GetString(0)),
                reader.GetString(1),
                $"{reader.GetString(2)} – {reader.GetString(3)}",
                reader.GetString(4),
                deadline,
                deadline.DayNumber - period.From.DayNumber,
                ParseContractStatus(reader.GetString(6))));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FixedCostReportRow>> GetFixedCostsAsync(
        DateOnly asOf,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT c.id, c.contract_number, s.supplier_number, s.supplier_name,
                   c.title, c.payment_frequency, c.currency_code, c.expected_amount_decimal
            FROM contracts c
            JOIN suppliers s ON s.id = c.supplier_id
            WHERE c.status IN ('active', 'notice_given')
              AND c.start_date <= $asOf
              AND (c.end_date IS NULL OR c.end_date >= $asOf)
              AND c.payment_frequency IN ('monthly', 'quarterly', 'semi_annual', 'annual')
              AND c.expected_amount_decimal IS NOT NULL
            ORDER BY c.currency_code, c.contract_number;
            """;
        command.Parameters.AddWithValue("$asOf", ToDbDate(asOf));

        var result = new List<FixedCostReportRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var frequency = ParsePaymentFrequency(reader.GetString(5));
            var expected = ReadDecimal(reader, 7);
            var monthly = frequency switch
            {
                ContractPaymentFrequency.Monthly => expected,
                ContractPaymentFrequency.Quarterly => expected / 3m,
                ContractPaymentFrequency.SemiAnnual => expected / 6m,
                ContractPaymentFrequency.Annual => expected / 12m,
                _ => 0m,
            };

            result.Add(new FixedCostReportRow(
                Guid.Parse(reader.GetString(0)),
                reader.GetString(1),
                $"{reader.GetString(2)} – {reader.GetString(3)}",
                reader.GetString(4),
                frequency,
                NormalizeCurrency(reader.GetString(6)),
                expected,
                decimal.Round(monthly, 2, MidpointRounding.AwayFromZero),
                decimal.Round(monthly * 12m, 2, MidpointRounding.AwayFromZero)));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<UnallocatedInvoiceCostSummary>> GetUnallocatedInvoiceCostsAsync(
        DateOnly asOf,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
        var lines = new Dictionary<Guid, InvoiceLineCostAccumulator>();

        await using (var command = connection.CreateCommand())
        {
            command.CommandText =
                """
                SELECT l.id, i.currency_code, l.net_amount_decimal
                FROM invoice_lines l
                JOIN invoices i ON i.id = l.invoice_id
                WHERE i.invoice_date <= $asOf
                  AND i.status IN ('open', 'disputed')
                ORDER BY i.invoice_date, i.invoice_number, l.position;
                """;
            command.Parameters.AddWithValue("$asOf", ToDbDate(asOf));

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                lines.Add(
                    Guid.Parse(reader.GetString(0)),
                    new InvoiceLineCostAccumulator(
                        NormalizeCurrency(reader.GetString(1)),
                        ReadDecimal(reader, 2)));
            }
        }

        if (lines.Count == 0)
        {
            return Array.Empty<UnallocatedInvoiceCostSummary>();
        }

        await using (var command = connection.CreateCommand())
        {
            command.CommandText =
                """
                SELECT invoice_line_id, net_amount_decimal
                FROM invoice_line_cost_allocations
                WHERE is_voided = 0
                ORDER BY invoice_line_id, created_at_utc;
                """;

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var lineId = Guid.Parse(reader.GetString(0));
                if (lines.TryGetValue(lineId, out var line))
                {
                    line.AllocatedAmount += ReadDecimal(reader, 1);
                }
            }
        }

        var groups = new Dictionary<string, UnallocatedAccumulator>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines.Values)
        {
            var remaining = Math.Max(0m, line.NetAmount - line.AllocatedAmount);
            if (remaining <= 0m)
            {
                continue;
            }

            if (!groups.TryGetValue(line.CurrencyCode, out var accumulator))
            {
                accumulator = new UnallocatedAccumulator();
                groups.Add(line.CurrencyCode, accumulator);
            }

            accumulator.LineCount++;
            accumulator.RemainingNetAmount += remaining;
        }

        return groups
            .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .Select(pair => new UnallocatedInvoiceCostSummary(
                pair.Key,
                pair.Value.LineCount,
                pair.Value.RemainingNetAmount))
            .ToArray();
    }

    private async Task<IReadOnlyList<CostBreakdownRow>> GetAssignedBankDebitCostsAsync(
        ReportingPeriod period,
        string dimensionIdExpression,
        string dimensionKeyExpression,
        string displayNameExpression,
        string joinClause,
        string additionalCondition,
        CancellationToken cancellationToken)
    {
        ValidatePeriod(period);
        await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        // All SQL fragments are hard-coded by the private callers above; no
        // user-supplied text is interpolated into the statement.
        command.CommandText =
            $"""
            SELECT {dimensionIdExpression}, {dimensionKeyExpression}, {displayNameExpression},
                   t.currency_code, t.amount_decimal
            FROM bank_transactions t
            JOIN bank_transaction_assignments a ON a.bank_transaction_id = t.id
            {joinClause}
            WHERE t.booking_date >= $from AND t.booking_date <= $to
              AND t.direction = 'debit'
              AND a.resolution_status <> 'ignored'
              AND {additionalCondition}
            ORDER BY t.booking_date, t.id;
            """;
        AddPeriodParameters(command, period);

        var groups = new Dictionary<CostKey, CostAccumulator>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            if (reader.IsDBNull(0) || reader.IsDBNull(1) || reader.IsDBNull(2))
            {
                continue;
            }

            var key = new CostKey(
                reader.GetString(1),
                reader.GetString(2),
                NormalizeCurrency(reader.GetString(3)));
            if (!groups.TryGetValue(key, out var accumulator))
            {
                accumulator = new CostAccumulator();
                groups.Add(key, accumulator);
            }

            accumulator.Amount += Math.Abs(ReadDecimal(reader, 4));
            accumulator.SourceCount++;
        }

        return ToCostRows(groups);
    }

    private async Task<IReadOnlyList<CostBreakdownRow>> GetInvoiceAllocationCostsAsync(
        ReportingPeriod period,
        string dimensionIdExpression,
        string dimensionKeyExpression,
        string displayNameExpression,
        string joinClause,
        string additionalCondition,
        CancellationToken cancellationToken)
    {
        ValidatePeriod(period);
        await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"""
            SELECT {dimensionIdExpression}, {dimensionKeyExpression}, {displayNameExpression},
                   i.currency_code, a.net_amount_decimal
            FROM invoice_line_cost_allocations a
            JOIN invoice_lines l ON l.id = a.invoice_line_id
            JOIN invoices i ON i.id = l.invoice_id
            {joinClause}
            WHERE i.invoice_date >= $from AND i.invoice_date <= $to
              AND i.status IN ('open', 'disputed')
              AND a.is_voided = 0
              AND {additionalCondition}
            ORDER BY i.invoice_date, i.invoice_number, l.position, a.created_at_utc;
            """;
        AddPeriodParameters(command, period);

        var groups = new Dictionary<CostKey, CostAccumulator>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            if (reader.IsDBNull(0) || reader.IsDBNull(1) || reader.IsDBNull(2))
            {
                continue;
            }

            var key = new CostKey(
                reader.GetString(1),
                reader.GetString(2),
                NormalizeCurrency(reader.GetString(3)));
            if (!groups.TryGetValue(key, out var accumulator))
            {
                accumulator = new CostAccumulator();
                groups.Add(key, accumulator);
            }

            accumulator.Amount += ReadDecimal(reader, 4);
            accumulator.SourceCount++;
        }

        return ToCostRows(groups);
    }

    private static IReadOnlyList<CostBreakdownRow> ToCostRows(
        Dictionary<CostKey, CostAccumulator> groups)
        => groups
            .OrderBy(pair => pair.Key.CurrencyCode, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(pair => pair.Value.Amount)
            .ThenBy(pair => pair.Key.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(pair => new CostBreakdownRow(
                pair.Key.DimensionKey,
                pair.Key.DisplayName,
                pair.Key.CurrencyCode,
                pair.Value.Amount,
                pair.Value.SourceCount))
            .ToArray();

    private Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
        => _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

    private static void ValidatePeriod(ReportingPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);
        if (period.To < period.From)
        {
            throw new ArgumentException("The reporting period end cannot be before its start.", nameof(period));
        }
    }

    private static void AddPeriodParameters(SqliteCommand command, ReportingPeriod period)
    {
        command.Parameters.AddWithValue("$from", ToDbDate(period.From));
        command.Parameters.AddWithValue("$to", ToDbDate(period.To));
    }

    private static string ToDbDate(DateOnly date)
        => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateOnly ReadDate(SqliteDataReader reader, int ordinal)
        => DateOnly.ParseExact(reader.GetString(ordinal), "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateOnly? ReadNullableDate(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : ReadDate(reader, ordinal);

    private static string? ReadNullableString(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static decimal ReadDecimal(SqliteDataReader reader, int ordinal)
        => decimal.Parse(reader.GetString(ordinal), NumberStyles.Number, CultureInfo.InvariantCulture);

    private static string NormalizeCurrency(string currencyCode)
        => currencyCode.Trim().ToUpperInvariant();

    private static InvoiceStatus ParseInvoiceStatus(string value)
        => value switch
        {
            "draft" => InvoiceStatus.Draft,
            "open" => InvoiceStatus.Open,
            "disputed" => InvoiceStatus.Disputed,
            "cancelled" => InvoiceStatus.Cancelled,
            _ => throw new InvalidDataException($"Unknown invoice status '{value}'."),
        };

    private static ContractStatus ParseContractStatus(string value)
        => value switch
        {
            "draft" => ContractStatus.Draft,
            "active" => ContractStatus.Active,
            "notice_given" => ContractStatus.NoticeGiven,
            "ended" => ContractStatus.Ended,
            _ => throw new InvalidDataException($"Unknown contract status '{value}'."),
        };

    private static ContractPaymentFrequency ParsePaymentFrequency(string value)
        => value switch
        {
            "none" => ContractPaymentFrequency.None,
            "one_time" => ContractPaymentFrequency.OneTime,
            "monthly" => ContractPaymentFrequency.Monthly,
            "quarterly" => ContractPaymentFrequency.Quarterly,
            "semi_annual" => ContractPaymentFrequency.SemiAnnual,
            "annual" => ContractPaymentFrequency.Annual,
            _ => throw new InvalidDataException($"Unknown contract payment frequency '{value}'."),
        };

    private sealed class CashAccumulator
    {
        public int TransactionCount { get; set; }
        public decimal Inflow { get; set; }
        public decimal Outflow { get; set; }
        public decimal NetAmount { get; set; }
    }

    private sealed record CostKey(string DimensionKey, string DisplayName, string CurrencyCode);

    private sealed class CostAccumulator
    {
        public decimal Amount { get; set; }
        public int SourceCount { get; set; }
    }

    private sealed class InvoiceAccumulator
    {
        public InvoiceAccumulator(
            Guid id,
            string invoiceNumber,
            string supplierDisplayName,
            string? externalInvoiceNumber,
            DateOnly invoiceDate,
            DateOnly? dueDate,
            InvoiceStatus status,
            string currencyCode)
        {
            Id = id;
            InvoiceNumber = invoiceNumber;
            SupplierDisplayName = supplierDisplayName;
            ExternalInvoiceNumber = externalInvoiceNumber;
            InvoiceDate = invoiceDate;
            DueDate = dueDate;
            Status = status;
            CurrencyCode = currencyCode;
        }

        public Guid Id { get; }
        public string InvoiceNumber { get; }
        public string SupplierDisplayName { get; }
        public string? ExternalInvoiceNumber { get; }
        public DateOnly InvoiceDate { get; }
        public DateOnly? DueDate { get; }
        public InvoiceStatus Status { get; }
        public string CurrencyCode { get; }
        public decimal GrossAmount { get; set; }
        public decimal PaidAmount { get; set; }
    }

    private sealed class InvoiceLineCostAccumulator
    {
        public InvoiceLineCostAccumulator(string currencyCode, decimal netAmount)
        {
            CurrencyCode = currencyCode;
            NetAmount = netAmount;
        }

        public string CurrencyCode { get; }
        public decimal NetAmount { get; }
        public decimal AllocatedAmount { get; set; }
    }

    private sealed class UnallocatedAccumulator
    {
        public int LineCount { get; set; }
        public decimal RemainingNetAmount { get; set; }
    }
}
