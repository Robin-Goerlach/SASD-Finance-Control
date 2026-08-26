using System.Globalization;
using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Contracts;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Persistence.Repositories;

/// <summary>SQLite persistence for contracts and subscriptions.</summary>
public sealed class SqliteContractRepository : IContractRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the repository.</summary>
    public SqliteContractRepository(
        SqliteConnectionFactory connectionFactory,
        IApplicationClock clock)
    {
        _connectionFactory = connectionFactory;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<string> ReserveNextContractNumberAsync(
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO number_sequences (sequence_name, current_value)
            VALUES ('contract', 1)
            ON CONFLICT(sequence_name)
            DO UPDATE SET current_value = current_value + 1
            RETURNING current_value;
            """;

        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        var sequence = Convert.ToInt64(scalar, CultureInfo.InvariantCulture);
        return $"CON-{sequence:000000}";
    }

    /// <inheritdoc />
    public async Task AddAsync(Contract contract, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contract);
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO contracts (
                id, contract_number, supplier_id, title, contract_type,
                external_contract_number, status, start_date, end_date,
                next_cancellation_deadline, notice_period_days,
                auto_renewal, renewal_period_months, expected_amount_decimal,
                currency_code, payment_frequency, first_expected_payment_date,
                notes, created_at_utc, updated_at_utc)
            VALUES (
                $id, $contractNumber, $supplierId, $title, $contractType,
                $externalContractNumber, $status, $startDate, $endDate,
                $nextCancellationDeadline, $noticePeriodDays,
                $autoRenewal, $renewalPeriodMonths, $expectedAmount,
                $currencyCode, $paymentFrequency, $firstExpectedPaymentDate,
                $notes, $createdAtUtc, $updatedAtUtc);
            """;
        AddParameters(command, contract);
        var now = _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        command.Parameters.AddWithValue("$createdAtUtc", now);
        command.Parameters.AddWithValue("$updatedAtUtc", now);

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new DuplicateMasterDataException(
                "Die Vertragsnummer ist bereits vergeben oder der Vertrag verletzt eine Datenregel.",
                exception);
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(Contract contract, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contract);
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE contracts
            SET supplier_id = $supplierId,
                title = $title,
                contract_type = $contractType,
                external_contract_number = $externalContractNumber,
                status = $status,
                start_date = $startDate,
                end_date = $endDate,
                next_cancellation_deadline = $nextCancellationDeadline,
                notice_period_days = $noticePeriodDays,
                auto_renewal = $autoRenewal,
                renewal_period_months = $renewalPeriodMonths,
                expected_amount_decimal = $expectedAmount,
                currency_code = $currencyCode,
                payment_frequency = $paymentFrequency,
                first_expected_payment_date = $firstExpectedPaymentDate,
                notes = $notes,
                updated_at_utc = $updatedAtUtc
            WHERE id = $id;
            """;
        AddParameters(command, contract);
        command.Parameters.AddWithValue(
            "$updatedAtUtc",
            _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture));

        var affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        if (affected != 1)
        {
            throw new MasterDataNotFoundException("Der Vertrag wurde beim Speichern nicht gefunden.");
        }
    }

    /// <inheritdoc />
    public async Task<Contract?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ContractSelect + " WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id.ToString("D"));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
            ? ReadContract(reader)
            : null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Contract>> SearchAsync(
        ContractSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var conditions = new List<string>();

        if (!criteria.IncludeEnded)
        {
            conditions.Add("status <> 'ended'");
        }

        if (criteria.SupplierId is Guid supplierId)
        {
            conditions.Add("supplier_id = $supplierId");
            command.Parameters.AddWithValue("$supplierId", supplierId.ToString("D"));
        }

        if (criteria.Status is ContractStatus status)
        {
            conditions.Add("status = $status");
            command.Parameters.AddWithValue("$status", ToDatabaseStatus(status));
        }

        if (!string.IsNullOrWhiteSpace(criteria.SearchText))
        {
            conditions.Add(
                "(contract_number LIKE $search COLLATE NOCASE " +
                "OR title LIKE $search COLLATE NOCASE " +
                "OR contract_type LIKE $search COLLATE NOCASE " +
                "OR external_contract_number LIKE $search COLLATE NOCASE " +
                "OR notes LIKE $search COLLATE NOCASE)");
            command.Parameters.AddWithValue("$search", $"%{criteria.SearchText.Trim()}%");
        }

        command.CommandText = ContractSelect
            + (conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions))
            + " ORDER BY CASE status WHEN 'active' THEN 0 WHEN 'notice_given' THEN 1 WHEN 'draft' THEN 2 ELSE 3 END, "
            + "COALESCE(next_cancellation_deadline, '9999-12-31'), title COLLATE NOCASE;";

        var result = new List<Contract>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            result.Add(ReadContract(reader));
        }

        return result;
    }

    private const string ContractSelect =
        """
        SELECT id, contract_number, supplier_id, title, contract_type,
               external_contract_number, status, start_date, end_date,
               next_cancellation_deadline, notice_period_days,
               auto_renewal, renewal_period_months, expected_amount_decimal,
               currency_code, payment_frequency, first_expected_payment_date,
               notes
        FROM contracts
        """;

    private static void AddParameters(SqliteCommand command, Contract contract)
    {
        command.Parameters.AddWithValue("$id", contract.Id.ToString("D"));
        command.Parameters.AddWithValue("$contractNumber", contract.ContractNumber);
        command.Parameters.AddWithValue("$supplierId", contract.SupplierId.ToString("D"));
        command.Parameters.AddWithValue("$title", contract.Title);
        command.Parameters.AddWithValue("$contractType", contract.ContractType);
        AddNullable(command, "$externalContractNumber", contract.ExternalContractNumber);
        command.Parameters.AddWithValue("$status", ToDatabaseStatus(contract.Status));
        command.Parameters.AddWithValue("$startDate", FormatDate(contract.StartDate));
        AddNullable(command, "$endDate", contract.EndDate is DateOnly end ? FormatDate(end) : null);
        AddNullable(
            command,
            "$nextCancellationDeadline",
            contract.NextCancellationDeadline is DateOnly deadline ? FormatDate(deadline) : null);
        command.Parameters.AddWithValue(
            "$noticePeriodDays",
            (object?)contract.NoticePeriodDays ?? DBNull.Value);
        command.Parameters.AddWithValue("$autoRenewal", contract.AutoRenewal ? 1 : 0);
        command.Parameters.AddWithValue(
            "$renewalPeriodMonths",
            (object?)contract.RenewalPeriodMonths ?? DBNull.Value);
        AddNullable(
            command,
            "$expectedAmount",
            contract.ExpectedAmount?.ToString(CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$currencyCode", contract.CurrencyCode);
        command.Parameters.AddWithValue("$paymentFrequency", ToDatabaseFrequency(contract.PaymentFrequency));
        AddNullable(
            command,
            "$firstExpectedPaymentDate",
            contract.FirstExpectedPaymentDate is DateOnly first ? FormatDate(first) : null);
        AddNullable(command, "$notes", contract.Notes);
    }

    private static Contract ReadContract(SqliteDataReader reader)
        => Contract.Restore(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            Guid.Parse(reader.GetString(2)),
            reader.GetString(3),
            reader.GetString(4),
            ReadNullableString(reader, 5),
            ParseStatus(reader.GetString(6)),
            ReadDate(reader, 7)!.Value,
            ReadDate(reader, 8),
            ReadDate(reader, 9),
            reader.IsDBNull(10) ? null : reader.GetInt32(10),
            reader.GetInt32(11) == 1,
            reader.IsDBNull(12) ? null : reader.GetInt32(12),
            reader.IsDBNull(13)
                ? null
                : decimal.Parse(reader.GetString(13), CultureInfo.InvariantCulture),
            reader.GetString(14),
            ParseFrequency(reader.GetString(15)),
            ReadDate(reader, 16),
            ReadNullableString(reader, 17));

    private static DateOnly? ReadDate(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal)
            ? null
            : DateOnly.ParseExact(reader.GetString(ordinal), "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? ReadNullableString(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static string FormatDate(DateOnly value)
        => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string ToDatabaseStatus(ContractStatus status)
        => status switch
        {
            ContractStatus.Draft => "draft",
            ContractStatus.Active => "active",
            ContractStatus.NoticeGiven => "notice_given",
            ContractStatus.Ended => "ended",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown contract status."),
        };

    private static ContractStatus ParseStatus(string value)
        => value switch
        {
            "draft" => ContractStatus.Draft,
            "active" => ContractStatus.Active,
            "notice_given" => ContractStatus.NoticeGiven,
            "ended" => ContractStatus.Ended,
            _ => throw new InvalidDataException($"Unknown contract status '{value}'."),
        };

    private static string ToDatabaseFrequency(ContractPaymentFrequency frequency)
        => frequency switch
        {
            ContractPaymentFrequency.None => "none",
            ContractPaymentFrequency.OneTime => "one_time",
            ContractPaymentFrequency.Monthly => "monthly",
            ContractPaymentFrequency.Quarterly => "quarterly",
            ContractPaymentFrequency.SemiAnnual => "semi_annual",
            ContractPaymentFrequency.Annual => "annual",
            _ => throw new ArgumentOutOfRangeException(nameof(frequency), frequency, "Unknown payment frequency."),
        };

    private static ContractPaymentFrequency ParseFrequency(string value)
        => value switch
        {
            "none" => ContractPaymentFrequency.None,
            "one_time" => ContractPaymentFrequency.OneTime,
            "monthly" => ContractPaymentFrequency.Monthly,
            "quarterly" => ContractPaymentFrequency.Quarterly,
            "semi_annual" => ContractPaymentFrequency.SemiAnnual,
            "annual" => ContractPaymentFrequency.Annual,
            _ => throw new InvalidDataException($"Unknown payment frequency '{value}'."),
        };

    private static void AddNullable(SqliteCommand command, string name, string? value)
        => command.Parameters.AddWithValue(name, (object?)value ?? DBNull.Value);
}
