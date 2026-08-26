using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Sasd.FinanceControl.Application.Invoices;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Sasd.FinanceControl.Infrastructure.Persistence;
using Sasd.FinanceControl.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Sasd.FinanceControl.Infrastructure.Tests;

public sealed class SqliteInvoicePersistenceTests : IDisposable
{
    private readonly string _directory;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 8, 26, 15, 0, 0, TimeSpan.Zero));

    public SqliteInvoicePersistenceTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "SasdFinanceInvoiceTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _connectionFactory = new SqliteConnectionFactory(Path.Combine(_directory, "finance-control-test.db"));
    }

    [Fact]
    public async Task AddAndGetAsync_RoundTripsInvoiceAndStableLines()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync();
        var repository = new SqliteInvoiceRepository(_connectionFactory, _clock);
        var number = await repository.ReserveNextInvoiceNumberAsync();
        var line = InvoiceLine.Create(1, "Hosting", 3m, "Monat", 12.3456m, 19m);
        var invoice = Invoice.Create(
            number,
            supplier.Id,
            "EXT-9001",
            new DateOnly(2026, 8, 26),
            new DateOnly(2026, 9, 9),
            null,
            null,
            InvoiceStatus.Open,
            "EUR",
            "Roundtrip",
            [line]);

        await repository.AddAsync(invoice);
        var restored = await repository.GetByIdAsync(invoice.Id);

        Assert.NotNull(restored);
        Assert.Equal("INV-000001", restored!.InvoiceNumber);
        Assert.Equal(line.Id, restored.Lines[0].Id);
        Assert.Equal(12.3456m, restored.Lines[0].UnitPriceNet);
        Assert.Equal(line.GrossAmount, restored.GrossAmount);
    }

    [Fact]
    public async Task UpdateAsync_PreservesExistingLineAndAddsNewLine()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync();
        var repository = new SqliteInvoiceRepository(_connectionFactory, _clock);
        var oldLine = InvoiceLine.Create(1, "Old", 1m, null, 10m, 19m);
        var invoice = Invoice.Create(
            await repository.ReserveNextInvoiceNumberAsync(),
            supplier.Id,
            "EXT-1",
            new DateOnly(2026, 8, 1),
            null,
            null,
            null,
            InvoiceStatus.Open,
            "EUR",
            null,
            [oldLine]);
        await repository.AddAsync(invoice);

        var newLine = InvoiceLine.Create(2, "New", 1m, null, 5m, 0m);
        invoice.Update(
            supplier.Id,
            "EXT-1",
            invoice.InvoiceDate,
            null,
            null,
            null,
            InvoiceStatus.Open,
            "EUR",
            null,
            [InvoiceLine.Revise(oldLine.Id, 1, "Updated", 2m, null, 10m, 19m), newLine]);
        await repository.UpdateAsync(invoice);
        var restored = await repository.GetByIdAsync(invoice.Id);

        Assert.NotNull(restored);
        Assert.Equal(2, restored!.Lines.Count);
        Assert.Equal(oldLine.Id, restored.Lines[0].Id);
        Assert.Equal(newLine.Id, restored.Lines[1].Id);
        Assert.Equal("Updated", restored.Lines[0].Description);
    }

    [Fact]
    public async Task UpdateAsync_RemovingMiddleLine_ReindexesRemainingLinesWithoutUniqueConstraintFailure()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync();
        var repository = new SqliteInvoiceRepository(_connectionFactory, _clock);
        var first = InvoiceLine.Create(1, "First", 1m, null, 10m, 19m);
        var removed = InvoiceLine.Create(2, "Remove me", 1m, null, 20m, 19m);
        var third = InvoiceLine.Create(3, "Third", 1m, null, 30m, 19m);
        var invoice = Invoice.Create(
            await repository.ReserveNextInvoiceNumberAsync(),
            supplier.Id,
            "EXT-REINDEX",
            new DateOnly(2026, 8, 26),
            null,
            null,
            null,
            InvoiceStatus.Open,
            "EUR",
            null,
            [first, removed, third]);
        await repository.AddAsync(invoice);

        invoice.Update(
            supplier.Id,
            invoice.ExternalInvoiceNumber,
            invoice.InvoiceDate,
            invoice.DueDate,
            invoice.ServicePeriodFrom,
            invoice.ServicePeriodTo,
            invoice.Status,
            invoice.CurrencyCode,
            invoice.Notes,
            [
                InvoiceLine.Revise(first.Id, 1, first.Description, first.Quantity, first.Unit, first.UnitPriceNet, first.TaxRatePercent),
                InvoiceLine.Revise(third.Id, 2, third.Description, third.Quantity, third.Unit, third.UnitPriceNet, third.TaxRatePercent),
            ]);

        await repository.UpdateAsync(invoice);
        var restored = await repository.GetByIdAsync(invoice.Id);

        Assert.NotNull(restored);
        Assert.Equal(2, restored!.Lines.Count);
        Assert.Equal(first.Id, restored.Lines[0].Id);
        Assert.Equal(third.Id, restored.Lines[1].Id);
        Assert.Equal(2, restored.Lines[1].Position);
        Assert.DoesNotContain(restored.Lines, line => line.Id == removed.Id);
    }

    [Fact]
    public async Task ExternalInvoiceNumberExistsAsync_IsScopedBySupplier()
    {
        await CreateInitializer().InitializeAsync();
        var supplier1 = await CreateSupplierAsync("Supplier A");
        var supplier2 = await CreateSupplierAsync("Supplier B");
        var repository = new SqliteInvoiceRepository(_connectionFactory, _clock);
        var invoice = CreateInvoice(await repository.ReserveNextInvoiceNumberAsync(), supplier1.Id, "EXT-42");
        await repository.AddAsync(invoice);

        Assert.True(await repository.ExternalInvoiceNumberExistsAsync(supplier1.Id, "ext-42", null));
        Assert.False(await repository.ExternalInvoiceNumberExistsAsync(supplier2.Id, "EXT-42", null));
        Assert.False(await repository.ExternalInvoiceNumberExistsAsync(supplier1.Id, "EXT-42", invoice.Id));
    }

    [Fact]
    public async Task Migration6_InvoiceCannotBeDeletedOrRenumbered()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync();
        var repository = new SqliteInvoiceRepository(_connectionFactory, _clock);
        var invoice = CreateInvoice(await repository.ReserveNextInvoiceNumberAsync(), supplier.Id, "EXT-1");
        await repository.AddAsync(invoice);

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        var update = await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE invoices SET invoice_number = 'INV-999999' WHERE id = $id;";
            command.Parameters.AddWithValue("$id", invoice.Id.ToString("D"));
            await command.ExecuteNonQueryAsync();
        });
        Assert.Contains("identity", update.Message, StringComparison.OrdinalIgnoreCase);

        var delete = await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM invoices WHERE id = $id;";
            command.Parameters.AddWithValue("$id", invoice.Id.ToString("D"));
            await command.ExecuteNonQueryAsync();
        });
        Assert.Contains("cannot be deleted", delete.Message, StringComparison.OrdinalIgnoreCase);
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

    private async Task<Supplier> CreateSupplierAsync(string name = "Example Supplier")
    {
        var repository = new SqliteSupplierRepository(_connectionFactory, _clock);
        var supplier = Supplier.Create(
            await repository.ReserveNextSupplierNumberAsync(),
            name,
            "Supplier");
        await repository.AddAsync(supplier);
        return supplier;
    }

    private static Invoice CreateInvoice(string number, Guid supplierId, string externalNumber)
        => Invoice.Create(
            number,
            supplierId,
            externalNumber,
            new DateOnly(2026, 8, 26),
            new DateOnly(2026, 9, 9),
            null,
            null,
            InvoiceStatus.Open,
            "EUR",
            null,
            [InvoiceLine.Create(1, "Service", 1m, "Monat", 100m, 19m)]);

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow) => UtcNow = utcNow;
        public DateTimeOffset UtcNow { get; }
    }
}
