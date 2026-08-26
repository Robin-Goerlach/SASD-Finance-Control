using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Sasd.FinanceControl.Infrastructure.Persistence;
using Sasd.FinanceControl.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Sasd.FinanceControl.Infrastructure.Tests;

public sealed class SqliteDocumentPersistenceTests : IDisposable
{
    private readonly string _directory;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 8, 26, 5, 30, 0, TimeSpan.Zero));

    public SqliteDocumentPersistenceTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "SasdFinanceControlDocumentDbTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _connectionFactory = new SqliteConnectionFactory(Path.Combine(_directory, "finance-control-test.db"));
    }

    [Fact]
    public async Task InitializeAsync_ExistingMilestoneTwoDatabase_AppliesDocumentMigrationOnce()
    {
        var initializer = CreateInitializer();

        await initializer.InitializeAsync();
        await initializer.InitializeAsync();

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM schema_migrations WHERE version = 2;";
        var count = Convert.ToInt64(await command.ExecuteScalarAsync());

        Assert.Equal(1L, count);
    }

    [Fact]
    public async Task DocumentRepository_RoundTripAndSupplierFilter_PreserveMetadataAndLink()
    {
        await CreateInitializer().InitializeAsync();
        var supplierRepository = new SqliteSupplierRepository(_connectionFactory, _clock);
        var supplier = Supplier.Create(await supplierRepository.ReserveNextSupplierNumberAsync(), "Example GmbH", "Hosting");
        await supplierRepository.AddAsync(supplier);

        var repository = new SqliteDocumentRepository(_connectionFactory, _clock);
        var document = CreateDocument(new string('c', 64));
        var link = DocumentLink.Create(document.Id, DocumentLinkTargetType.Supplier, supplier.Id, _clock.UtcNow);
        await repository.AddAsync(document, [link]);

        var restored = await repository.GetByIdAsync(document.Id);
        var links = await repository.GetLinksAsync(document.Id);
        var filtered = await repository.SearchAsync(new DocumentSearchCriteria(null, null, supplier.Id));

        Assert.NotNull(restored);
        Assert.Equal(document.Sha256Hash, restored!.Sha256Hash);
        Assert.Equal(document.DocumentDate, restored.DocumentDate);
        Assert.Single(links);
        Assert.Equal(supplier.Id, links[0].TargetId);
        Assert.Single(filtered);
        Assert.Equal(document.Id, filtered[0].Id);
    }

    [Fact]
    public async Task DocumentRepository_DuplicateSha256_ThrowsDuplicateContentException()
    {
        await CreateInitializer().InitializeAsync();
        var repository = new SqliteDocumentRepository(_connectionFactory, _clock);
        var first = CreateDocument(new string('d', 64));
        var second = ArchivedDocument.Create(
            DocumentType.Other,
            "another-file.bin",
            new string('d', 64) + ".bin",
            "application/octet-stream",
            first.FileSize,
            first.Sha256Hash,
            $"dd/dd/{new string('d', 64)}.bin",
            null,
            null,
            null,
            _clock.UtcNow);
        await repository.AddAsync(first, []);

        var action = () => repository.AddAsync(second, []);

        await Assert.ThrowsAsync<DuplicateDocumentContentException>(action);
    }

    [Fact]
    public async Task AddLinkIfMissingAsync_SameRelationshipTwice_IsIdempotent()
    {
        await CreateInitializer().InitializeAsync();
        var repository = new SqliteDocumentRepository(_connectionFactory, _clock);
        var document = CreateDocument(new string('e', 64));
        await repository.AddAsync(document, []);
        var supplierId = Guid.NewGuid();

        var first = await repository.AddLinkIfMissingAsync(
            DocumentLink.Create(document.Id, DocumentLinkTargetType.Supplier, supplierId, _clock.UtcNow));
        var second = await repository.AddLinkIfMissingAsync(
            DocumentLink.Create(document.Id, DocumentLinkTargetType.Supplier, supplierId, _clock.UtcNow));

        Assert.True(first);
        Assert.False(second);
        Assert.Single(await repository.GetLinksAsync(document.Id));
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

    private ArchivedDocument CreateDocument(string hash)
        => ArchivedDocument.Create(
            DocumentType.Invoice,
            "invoice.pdf",
            hash + ".pdf",
            "application/pdf",
            123,
            hash,
            $"{hash[..2]}/{hash.Substring(2, 2)}/{hash}.pdf",
            new DateOnly(2026, 8, 25),
            "Portal",
            "Imported in test",
            _clock.UtcNow);

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow) => UtcNow = utcNow;
        public DateTimeOffset UtcNow { get; }
    }
}
