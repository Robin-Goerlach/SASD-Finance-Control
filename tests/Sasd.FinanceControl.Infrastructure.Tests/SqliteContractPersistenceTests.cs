using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Sasd.FinanceControl.Application.Contracts;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Sasd.FinanceControl.Infrastructure.Persistence;
using Sasd.FinanceControl.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Sasd.FinanceControl.Infrastructure.Tests;

public sealed class SqliteContractPersistenceTests : IDisposable
{
    private readonly string _directory;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 8, 26, 13, 30, 0, TimeSpan.Zero));

    public SqliteContractPersistenceTests()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "SasdFinanceContractTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _connectionFactory = new SqliteConnectionFactory(Path.Combine(_directory, "finance-control-test.db"));
    }

    [Fact]
    public async Task AddAndGetAsync_RoundTripsContractWithoutDecimalPrecisionLoss()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync();
        var repository = new SqliteContractRepository(_connectionFactory, _clock);
        var number = await repository.ReserveNextContractNumberAsync();
        var contract = CreateContract(number, supplier.Id, 1234.5678m);

        await repository.AddAsync(contract);
        var restored = await repository.GetByIdAsync(contract.Id);

        Assert.NotNull(restored);
        var actual = restored!;
        Assert.Equal("CON-000001", actual.ContractNumber);
        Assert.Equal(1234.5678m, actual.ExpectedAmount);
        Assert.Equal(ContractPaymentFrequency.Monthly, actual.PaymentFrequency);
        Assert.Equal(new DateOnly(2027, 6, 30), actual.NextCancellationDeadline);
    }

    [Fact]
    public async Task AddAsync_TwoContracts_KeepsBothRowsIndependent()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync();
        var repository = new SqliteContractRepository(_connectionFactory, _clock);
        var first = CreateContract(await repository.ReserveNextContractNumberAsync(), supplier.Id, 49.90m);
        var second = Contract.Create(
            await repository.ReserveNextContractNumberAsync(),
            supplier.Id,
            "Business Internet",
            "Telekommunikation",
            "TEL-2026-02",
            ContractStatus.Active,
            new DateOnly(2026, 8, 1),
            null,
            new DateOnly(2027, 6, 30),
            30,
            true,
            12,
            79.90m,
            "EUR",
            ContractPaymentFrequency.Monthly,
            new DateOnly(2026, 8, 15),
            null);

        await repository.AddAsync(first);
        await repository.AddAsync(second);

        var all = await repository.SearchAsync(new ContractSearchCriteria(null, null, null, IncludeEnded: true));

        Assert.Equal(2, all.Count);
        Assert.Contains(all, item => item.Id == first.Id);
        Assert.Contains(all, item => item.Id == second.Id);
    }

    [Fact]
    public async Task SearchAsync_FiltersEndedContractsByDefault()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync();
        var repository = new SqliteContractRepository(_connectionFactory, _clock);

        var active = CreateContract(await repository.ReserveNextContractNumberAsync(), supplier.Id, 10m);
        await repository.AddAsync(active);
        var ended = Contract.Create(
            await repository.ReserveNextContractNumberAsync(),
            supplier.Id,
            "Old Subscription",
            "Software",
            null,
            ContractStatus.Ended,
            new DateOnly(2024, 1, 1),
            new DateOnly(2025, 12, 31),
            null,
            null,
            false,
            null,
            null,
            "EUR",
            ContractPaymentFrequency.None,
            null,
            null);
        await repository.AddAsync(ended);

        var visible = await repository.SearchAsync(new ContractSearchCriteria(null, null, null, IncludeEnded: false));
        var all = await repository.SearchAsync(new ContractSearchCriteria(null, null, null, IncludeEnded: true));

        Assert.Single(visible);
        Assert.Equal(2, all.Count);
    }

    [Fact]
    public async Task Migration5_ContractCannotBeDeletedAndIdentityCannotBeRewritten()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync();
        var repository = new SqliteContractRepository(_connectionFactory, _clock);
        var contract = CreateContract(await repository.ReserveNextContractNumberAsync(), supplier.Id, 20m);
        await repository.AddAsync(contract);

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        var updateException = await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE contracts SET contract_number = 'CON-999999' WHERE id = $id;";
            command.Parameters.AddWithValue("$id", contract.Id.ToString("D"));
            await command.ExecuteNonQueryAsync();
        });
        Assert.Contains("identity", updateException.Message, StringComparison.OrdinalIgnoreCase);

        var deleteException = await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM contracts WHERE id = $id;";
            command.Parameters.AddWithValue("$id", contract.Id.ToString("D"));
            await command.ExecuteNonQueryAsync();
        });
        Assert.Contains("cannot be deleted", deleteException.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DocumentRepository_GetLinksByTargetAsync_ReturnsContractDocumentLink()
    {
        await CreateInitializer().InitializeAsync();
        var supplier = await CreateSupplierAsync();
        var contractRepository = new SqliteContractRepository(_connectionFactory, _clock);
        var contract = CreateContract(await contractRepository.ReserveNextContractNumberAsync(), supplier.Id, 20m);
        await contractRepository.AddAsync(contract);

        var documentRepository = new SqliteDocumentRepository(_connectionFactory, _clock);
        var document = ArchivedDocument.Create(
            DocumentType.Contract,
            "contract.pdf",
            "hash.pdf",
            "application/pdf",
            42,
            new string('A', 64),
            "AA/AA/hash.pdf",
            new DateOnly(2026, 8, 1),
            "Test",
            null,
            _clock.UtcNow);
        await documentRepository.AddAsync(document, []);
        await documentRepository.AddLinkIfMissingAsync(DocumentLink.Create(
            document.Id,
            DocumentLinkTargetType.Contract,
            contract.Id,
            _clock.UtcNow));

        var links = await documentRepository.GetLinksByTargetAsync(
            DocumentLinkTargetType.Contract,
            contract.Id);

        var link = Assert.Single(links);
        Assert.Equal(document.Id, link.DocumentId);
        Assert.Equal(contract.Id, link.TargetId);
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

    private async Task<Supplier> CreateSupplierAsync()
    {
        var repository = new SqliteSupplierRepository(_connectionFactory, _clock);
        var supplier = Supplier.Create(
            await repository.ReserveNextSupplierNumberAsync(),
            "Example Provider GmbH",
            "Hosting");
        await repository.AddAsync(supplier);
        return supplier;
    }

    private static Contract CreateContract(string number, Guid supplierId, decimal amount)
        => Contract.Create(
            number,
            supplierId,
            "Managed Server",
            "Hosting",
            "EXT-123",
            ContractStatus.Active,
            new DateOnly(2026, 8, 1),
            null,
            new DateOnly(2027, 6, 30),
            30,
            true,
            12,
            amount,
            "EUR",
            ContractPaymentFrequency.Monthly,
            new DateOnly(2026, 8, 15),
            "Test contract");

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow) => UtcNow = utcNow;
        public DateTimeOffset UtcNow { get; }
    }
}
