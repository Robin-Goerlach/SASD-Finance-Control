using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Sasd.FinanceControl.Application.Reports;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Sasd.FinanceControl.Infrastructure.Persistence;
using Sasd.FinanceControl.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Sasd.FinanceControl.Infrastructure.Tests;

public sealed class SqliteReportingPersistenceTests : IDisposable
{
    private readonly string _directory;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 8, 27, 7, 0, 0, TimeSpan.Zero));

    public SqliteReportingPersistenceTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "SasdFinanceReportingTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _connectionFactory = new SqliteConnectionFactory(Path.Combine(_directory, "finance-control-test.db"));
    }

    [Fact]
    public async Task ReportingRepository_AggregatesExactCashAndAssignedCostsWithoutFloatingPointSql()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync("Telekom");
        var category = await CreateCategoryAsync("Telekommunikation");
        var accountId = await InsertBankAccountAsync("EUR");

        var debit1 = await InsertBankTransactionAsync(accountId, new DateOnly(2026, 8, 5), -10.10m, "EUR", "debit", "Telefon 1");
        var debit2 = await InsertBankTransactionAsync(accountId, new DateOnly(2026, 8, 6), -20.20m, "EUR", "debit", "Telefon 2");
        await InsertBankTransactionAsync(accountId, new DateOnly(2026, 8, 7), 100.33m, "EUR", "credit", "Gutschrift");
        await InsertAssignmentAsync(debit1, supplier.Id, category.Id, "resolved");
        await InsertAssignmentAsync(debit2, supplier.Id, category.Id, "resolved");

        var repository = new SqliteReportingRepository(_connectionFactory);
        var period = new ReportingPeriod(new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 31));

        var cash = Assert.Single(await repository.GetCashFlowAsync(period));
        Assert.Equal("EUR", cash.CurrencyCode);
        Assert.Equal(3, cash.TransactionCount);
        Assert.Equal(100.33m, cash.Inflow);
        Assert.Equal(30.30m, cash.Outflow);
        Assert.Equal(70.03m, cash.NetAmount);

        var supplierCost = Assert.Single(await repository.GetSupplierCostsAsync(period));
        Assert.Equal("SUP-000001", supplierCost.DimensionKey);
        Assert.Equal("Telekom", supplierCost.DisplayName);
        Assert.Equal(30.30m, supplierCost.Amount);
        Assert.Equal(2, supplierCost.SourceCount);

        var categoryCost = Assert.Single(await repository.GetCategoryCostsAsync(period));
        Assert.Equal(category.Id.ToString("D"), categoryCost.DimensionKey);
        Assert.Equal("Telekommunikation", categoryCost.DisplayName);
        Assert.Equal(30.30m, categoryCost.Amount);

        var unresolved = Assert.Single(await repository.GetUnresolvedTransactionsAsync(period));
        Assert.Equal(100.33m, unresolved.Amount);
        Assert.Equal("Gutschrift", unresolved.RawDescription);
    }

    [Fact]
    public async Task ReportingRepository_DerivesOpenInvoiceAsOfCutoffAndRemainingNetAllocation()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync("Hosting GmbH");
        var invoice = await CreateInvoiceAsync(supplier.Id, "EUR", 100m, 19m, new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 10));
        var accountId = await InsertBankAccountAsync("EUR");
        var transactionId = await InsertBankTransactionAsync(accountId, new DateOnly(2026, 8, 15), -50m, "EUR", "debit", "Teilzahlung");
        await InsertInvoicePaymentAllocationAsync(invoice.Id, transactionId, 50m);

        var projectRepository = new SqliteProjectRepository(_connectionFactory, _clock);
        var project = FinanceProject.Create(await projectRepository.ReserveNextProjectNumberAsync(), "Finance Control", null, null, null);
        await projectRepository.AddAsync(project);
        var reconciliation = new SqliteReconciliationRepository(_connectionFactory);
        await reconciliation.AddInvoiceLineCostAllocationAsync(
            InvoiceLineCostAllocation.Create(invoice.Lines[0].Id, project.Id, null, 40m, null, _clock.UtcNow));

        var repository = new SqliteReportingRepository(_connectionFactory);

        var beforePayment = Assert.Single(await repository.GetOpenInvoicesAsync(new DateOnly(2026, 8, 10)));
        Assert.Equal(119m, beforePayment.GrossAmount);
        Assert.Equal(0m, beforePayment.PaidAmount);
        Assert.Equal(119m, beforePayment.OutstandingAmount);
        Assert.False(beforePayment.IsOverdue);

        var monthEnd = Assert.Single(await repository.GetOpenInvoicesAsync(new DateOnly(2026, 8, 31)));
        Assert.Equal(50m, monthEnd.PaidAmount);
        Assert.Equal(69m, monthEnd.OutstandingAmount);
        Assert.True(monthEnd.IsOverdue);

        var unallocated = Assert.Single(await repository.GetUnallocatedInvoiceCostsAsync(new DateOnly(2026, 8, 31)));
        Assert.Equal("EUR", unallocated.CurrencyCode);
        Assert.Equal(1, unallocated.InvoiceLineCount);
        Assert.Equal(60m, unallocated.RemainingNetAmount);

        var projectCost = Assert.Single(await repository.GetProjectCostsAsync(
            new ReportingPeriod(new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 31))));
        Assert.Equal("PRJ-000001", projectCost.DimensionKey);
        Assert.Equal(40m, projectCost.Amount);
    }

    [Fact]
    public async Task ReportingRepository_SeparatesProjectAndCostCenterDimensionsAndNormalizesFixedCosts()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync("Provider AG");
        var invoice = await CreateInvoiceAsync(supplier.Id, "EUR", 200m, 0m, new DateOnly(2026, 8, 3), null);

        var projectRepository = new SqliteProjectRepository(_connectionFactory, _clock);
        var project = FinanceProject.Create(await projectRepository.ReserveNextProjectNumberAsync(), "Projekt A", null, null, null);
        await projectRepository.AddAsync(project);
        var costCenterRepository = new SqliteCostCenterRepository(_connectionFactory, _clock);
        var costCenter = CostCenter.Create("IT", "IT-Infrastruktur", null);
        await costCenterRepository.AddAsync(costCenter);

        var reconciliation = new SqliteReconciliationRepository(_connectionFactory);
        await reconciliation.AddInvoiceLineCostAllocationAsync(
            InvoiceLineCostAllocation.Create(invoice.Lines[0].Id, project.Id, costCenter.Id, 80m, "Parallel dimensions", _clock.UtcNow));

        var contractRepository = new SqliteContractRepository(_connectionFactory, _clock);
        var contract = Contract.Create(
            await contractRepository.ReserveNextContractNumberAsync(),
            supplier.Id,
            "Jahreshosting",
            "Hosting",
            null,
            ContractStatus.Active,
            new DateOnly(2026, 1, 1),
            null,
            new DateOnly(2026, 8, 20),
            30,
            false,
            null,
            1200m,
            "EUR",
            ContractPaymentFrequency.Annual,
            new DateOnly(2026, 1, 1),
            null);
        await contractRepository.AddAsync(contract);

        var repository = new SqliteReportingRepository(_connectionFactory);
        var period = new ReportingPeriod(new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 31));

        var projectCost = Assert.Single(await repository.GetProjectCostsAsync(period));
        var costCenterCost = Assert.Single(await repository.GetCostCenterCostsAsync(period));
        Assert.Equal(80m, projectCost.Amount);
        Assert.Equal(80m, costCenterCost.Amount);
        Assert.Equal("IT", costCenterCost.DimensionKey);

        var fixedCost = Assert.Single(await repository.GetFixedCostsAsync(new DateOnly(2026, 8, 31)));
        Assert.Equal(1200m, fixedCost.ExpectedPaymentAmount);
        Assert.Equal(100m, fixedCost.MonthlyEquivalent);
        Assert.Equal(1200m, fixedCost.AnnualEquivalent);

        var deadline = Assert.Single(await repository.GetContractDeadlinesAsync(period));
        Assert.Equal(new DateOnly(2026, 8, 20), deadline.Deadline);
        Assert.Equal(19, deadline.DaysFromPeriodStart);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private SqliteDatabaseInitializer CreateInitializer()
        => new(_connectionFactory, _clock, NullLogger<SqliteDatabaseInitializer>.Instance);

    private async Task<Supplier> CreateSupplierAsync(string name)
    {
        var repository = new SqliteSupplierRepository(_connectionFactory, _clock);
        var supplier = Supplier.Create(await repository.ReserveNextSupplierNumberAsync(), name, "Dienstleister");
        await repository.AddAsync(supplier);
        return supplier;
    }

    private async Task<Category> CreateCategoryAsync(string name)
    {
        var repository = new SqliteCategoryRepository(_connectionFactory, _clock);
        var category = Category.Create(name);
        await repository.AddAsync(category);
        return category;
    }

    private async Task<Invoice> CreateInvoiceAsync(
        Guid supplierId,
        string currency,
        decimal unitPriceNet,
        decimal taxRate,
        DateOnly invoiceDate,
        DateOnly? dueDate)
    {
        var repository = new SqliteInvoiceRepository(_connectionFactory, _clock);
        var invoice = Invoice.Create(
            await repository.ReserveNextInvoiceNumberAsync(),
            supplierId,
            "EXT-" + Guid.NewGuid().ToString("N")[..8],
            invoiceDate,
            dueDate,
            null,
            null,
            InvoiceStatus.Open,
            currency,
            null,
            [InvoiceLine.Create(1, "Leistung", 1m, "Stk", unitPriceNet, taxRate)]);
        await repository.AddAsync(invoice);
        return invoice;
    }

    private async Task<Guid> InsertBankAccountAsync(string currency)
    {
        var id = Guid.NewGuid();
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO bank_accounts (
                id, display_name, bank_name, account_holder, iban, bic, currency_code,
                notes, is_active, created_at_utc, updated_at_utc)
            VALUES ($id, 'Geschäftskonto', 'Testbank', 'SASD', $iban, NULL, $currency,
                NULL, 1, $now, $now);
            """;
        command.Parameters.AddWithValue("$id", id.ToString("D"));
        command.Parameters.AddWithValue("$iban", "DE" + Guid.NewGuid().ToString("N")[..20].ToUpperInvariant());
        command.Parameters.AddWithValue("$currency", currency);
        command.Parameters.AddWithValue("$now", _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        await command.ExecuteNonQueryAsync();
        return id;
    }

    private async Task<int> InsertBankTransactionAsync(
        Guid accountId,
        DateOnly bookingDate,
        decimal amount,
        string currency,
        string direction,
        string description)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO bank_transactions (
                bank_account_id, booking_date, value_date, amount_decimal, currency_code,
                direction, raw_description, counterparty_name, counterparty_iban,
                mandate_reference, end_to_end_id, bank_reference, transaction_hash,
                is_reversal, imported_at_utc)
            VALUES ($account, $date, NULL, $amount, $currency, $direction, $description,
                'Testpartner', NULL, NULL, NULL, NULL, $hash, 0, $now);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$account", accountId.ToString("D"));
        command.Parameters.AddWithValue("$date", bookingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$amount", amount.ToString("G29", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$currency", currency);
        command.Parameters.AddWithValue("$direction", direction);
        command.Parameters.AddWithValue("$description", description);
        command.Parameters.AddWithValue("$hash", Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
        command.Parameters.AddWithValue("$now", _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        return checked((int)Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
    }

    private async Task InsertAssignmentAsync(int transactionId, Guid supplierId, Guid categoryId, string status)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO bank_transaction_assignments (
                bank_transaction_id, supplier_id, category_id, resolution_status,
                note, created_at_utc, updated_at_utc)
            VALUES ($transaction, $supplier, $category, $status, NULL, $now, $now);
            """;
        command.Parameters.AddWithValue("$transaction", transactionId);
        command.Parameters.AddWithValue("$supplier", supplierId.ToString("D"));
        command.Parameters.AddWithValue("$category", categoryId.ToString("D"));
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$now", _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        await command.ExecuteNonQueryAsync();
    }

    private async Task InsertInvoicePaymentAllocationAsync(Guid invoiceId, int transactionId, decimal amount)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO invoice_payment_allocations (
                id, invoice_id, bank_transaction_id, amount_decimal, note,
                created_at_utc, is_voided, voided_at_utc, void_reason)
            VALUES ($id, $invoice, $transaction, $amount, NULL, $now, 0, NULL, NULL);
            """;
        command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString("D"));
        command.Parameters.AddWithValue("$invoice", invoiceId.ToString("D"));
        command.Parameters.AddWithValue("$transaction", transactionId);
        command.Parameters.AddWithValue("$amount", amount.ToString("G29", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$now", _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        await command.ExecuteNonQueryAsync();
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : IApplicationClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
