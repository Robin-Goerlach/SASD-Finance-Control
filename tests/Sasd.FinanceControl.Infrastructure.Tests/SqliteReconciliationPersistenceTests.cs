using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Sasd.FinanceControl.Application.Reconciliation;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Sasd.FinanceControl.Infrastructure.Persistence;
using Sasd.FinanceControl.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Sasd.FinanceControl.Infrastructure.Tests;

public sealed class SqliteReconciliationPersistenceTests : IDisposable
{
    private readonly string _directory;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 8, 26, 16, 0, 0, TimeSpan.Zero));

    public SqliteReconciliationPersistenceTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "SasdFinanceReconciliationTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _connectionFactory = new SqliteConnectionFactory(Path.Combine(_directory, "finance-control-test.db"));
    }

    [Fact]
    public async Task Migration7_RoundTripsProjectCostCenterAndAllocations()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync();
        var invoice = await CreateInvoiceAsync(supplier.Id);
        var transactionId = await InsertBankTransactionAsync(-119m);
        var projects = new SqliteProjectRepository(_connectionFactory, _clock);
        var costCenters = new SqliteCostCenterRepository(_connectionFactory, _clock);
        var reconciliation = new SqliteReconciliationRepository(_connectionFactory);

        var project = FinanceProject.Create(await projects.ReserveNextProjectNumberAsync(), "Finance Control", null, null, null);
        await projects.AddAsync(project);
        var costCenter = CostCenter.Create("IT", "IT-Infrastruktur", null);
        await costCenters.AddAsync(costCenter);

        var payment = InvoicePaymentAllocation.Create(invoice.Id, transactionId, 119m, "Vollzahlung", _clock.UtcNow);
        await reconciliation.AddInvoicePaymentAllocationAsync(payment);
        var lineAllocation = InvoiceLineCostAllocation.Create(invoice.Lines[0].Id, project.Id, costCenter.Id, 100m, null, _clock.UtcNow);
        await reconciliation.AddInvoiceLineCostAllocationAsync(lineAllocation);

        var loadedPayments = await reconciliation.GetInvoicePaymentAllocationsAsync(invoice.Id, false);
        var loadedCosts = await reconciliation.GetInvoiceLineCostAllocationsAsync(invoice.Lines[0].Id, false);

        Assert.Single(loadedPayments);
        Assert.Equal(119m, loadedPayments[0].Amount);
        Assert.Single(loadedCosts);
        Assert.Equal(project.Id, loadedCosts[0].ProjectId);
        Assert.Equal(costCenter.Id, loadedCosts[0].CostCenterId);
        Assert.Equal(100m, loadedCosts[0].NetAmount);
    }

    [Fact]
    public async Task Migration7_VoidedPaymentRetainsHistoryAndReleasesTransactionCapacity()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync();
        var invoice = await CreateInvoiceAsync(supplier.Id);
        var transactionId = await InsertBankTransactionAsync(-119m);
        var repository = new SqliteReconciliationRepository(_connectionFactory);
        var allocation = InvoicePaymentAllocation.Create(invoice.Id, transactionId, 50m, null, _clock.UtcNow);
        await repository.AddInvoicePaymentAllocationAsync(allocation);

        allocation.Void(_clock.UtcNow.AddMinutes(1), "Testkorrektur");
        await repository.UpdateInvoicePaymentAllocationAsync(allocation);

        Assert.Equal(0m, await repository.GetActiveInvoiceAllocationTotalForTransactionAsync(transactionId));
        var history = await repository.GetInvoicePaymentAllocationsAsync(invoice.Id, true);
        Assert.Single(history);
        Assert.True(history[0].IsVoided);
        Assert.Equal("Testkorrektur", history[0].VoidReason);
    }

    [Fact]
    public async Task Migration7_AllocatedInvoiceLineCannotBeChangedUntilAllocationIsVoided()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync();
        var invoice = await CreateInvoiceAsync(supplier.Id);
        var projects = new SqliteProjectRepository(_connectionFactory, _clock);
        var reconciliation = new SqliteReconciliationRepository(_connectionFactory);
        var project = FinanceProject.Create(await projects.ReserveNextProjectNumberAsync(), "Project", null, null, null);
        await projects.AddAsync(project);
        var allocation = InvoiceLineCostAllocation.Create(invoice.Lines[0].Id, project.Id, null, 50m, null, _clock.UtcNow);
        await reconciliation.AddInvoiceLineCostAllocationAsync(allocation);

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        var exception = await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE invoice_lines SET description = 'Changed' WHERE id = $id;";
            command.Parameters.AddWithValue("$id", invoice.Lines[0].Id.ToString("D"));
            await command.ExecuteNonQueryAsync();
        });

        Assert.Contains("cannot be changed", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Migration7_AllocationRowsCannotBePhysicallyDeleted()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync();
        var invoice = await CreateInvoiceAsync(supplier.Id);
        var transactionId = await InsertBankTransactionAsync(-119m);
        var repository = new SqliteReconciliationRepository(_connectionFactory);
        var allocation = InvoicePaymentAllocation.Create(invoice.Id, transactionId, 10m, null, _clock.UtcNow);
        await repository.AddInvoicePaymentAllocationAsync(allocation);

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        var exception = await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM invoice_payment_allocations WHERE id = $id;";
            command.Parameters.AddWithValue("$id", allocation.Id.ToString("D"));
            await command.ExecuteNonQueryAsync();
        });

        Assert.Contains("cannot be deleted", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    private SqliteDatabaseInitializer CreateInitializer()
        => new(_connectionFactory, _clock, NullLogger<SqliteDatabaseInitializer>.Instance);

    private async Task<Supplier> CreateSupplierAsync()
    {
        var repository = new SqliteSupplierRepository(_connectionFactory, _clock);
        var supplier = Supplier.Create(await repository.ReserveNextSupplierNumberAsync(), "Telekom", "Telekommunikation");
        await repository.AddAsync(supplier);
        return supplier;
    }

    private async Task<Invoice> CreateInvoiceAsync(Guid supplierId)
    {
        var repository = new SqliteInvoiceRepository(_connectionFactory, _clock);
        var invoice = Invoice.Create(
            await repository.ReserveNextInvoiceNumberAsync(),
            supplierId,
            "EXT-4711",
            new DateOnly(2026, 8, 1),
            new DateOnly(2026, 8, 20),
            null,
            null,
            InvoiceStatus.Open,
            "EUR",
            null,
            [InvoiceLine.Create(1, "Telefon", 1m, "Monat", 100m, 19m)]);
        await repository.AddAsync(invoice);
        return invoice;
    }

    private async Task<int> InsertBankTransactionAsync(decimal amount)
    {
        var accountId = Guid.NewGuid();
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        await using (var account = connection.CreateCommand())
        {
            account.CommandText =
                """
                INSERT INTO bank_accounts (
                    id, display_name, bank_name, account_holder, iban, bic, currency_code,
                    notes, is_active, created_at_utc, updated_at_utc)
                VALUES ($id, 'Testkonto', 'Testbank', 'SASD', $iban, NULL, 'EUR', NULL, 1, $now, $now);
                """;
            account.Parameters.AddWithValue("$id", accountId.ToString("D"));
            account.Parameters.AddWithValue("$iban", "DE" + Guid.NewGuid().ToString("N")[..20].ToUpperInvariant());
            account.Parameters.AddWithValue("$now", _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture));
            await account.ExecuteNonQueryAsync();
        }

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO bank_transactions (
                bank_account_id, booking_date, value_date, amount_decimal, currency_code,
                direction, raw_description, counterparty_name, counterparty_iban,
                mandate_reference, end_to_end_id, bank_reference, transaction_hash,
                is_reversal, imported_at_utc)
            VALUES ($account, '2026-08-15', NULL, $amount, 'EUR', 'debit',
                'SEPA LASTSCHRIFT', 'Telekom', NULL, NULL, NULL, NULL, $hash, 0, $now);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$account", accountId.ToString("D"));
        command.Parameters.AddWithValue("$amount", amount.ToString("G29", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$hash", Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
        command.Parameters.AddWithValue("$now", _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        return checked((int)Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : IApplicationClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
