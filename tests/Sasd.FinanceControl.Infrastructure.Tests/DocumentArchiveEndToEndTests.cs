using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Sasd.FinanceControl.Infrastructure.Documents;
using Sasd.FinanceControl.Infrastructure.Persistence;
using Sasd.FinanceControl.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Sasd.FinanceControl.Infrastructure.Tests;

/// <summary>
/// Exercises the Milestone 3 application service against the real SQLite and
/// file-system infrastructure implementations.
/// </summary>
public sealed class DocumentArchiveEndToEndTests : IDisposable
{
    private readonly string _directory;
    private readonly string _incomingDirectory;
    private readonly string _archiveDirectory;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 8, 26, 6, 0, 0, TimeSpan.Zero));

    public DocumentArchiveEndToEndTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "SasdFinanceControlDocumentE2e", Guid.NewGuid().ToString("N"));
        _incomingDirectory = Path.Combine(_directory, "incoming");
        _archiveDirectory = Path.Combine(_directory, "archive");
        Directory.CreateDirectory(_incomingDirectory);
        Directory.CreateDirectory(_archiveDirectory);
        _connectionFactory = new SqliteConnectionFactory(Path.Combine(_directory, "finance-control-test.db"));
    }

    [Fact]
    public async Task ImportSameFileTwice_ReusesContentAndKeepsIntegrity()
    {
        await new SqliteDatabaseInitializer(
            _connectionFactory,
            _clock,
            NullLogger<SqliteDatabaseInitializer>.Instance).InitializeAsync();

        var suppliers = new SqliteSupplierRepository(_connectionFactory, _clock);
        var supplier = Supplier.Create(
            await suppliers.ReserveNextSupplierNumberAsync(),
            "Example Supplier GmbH",
            "Office");
        await suppliers.AddAsync(supplier);

        var storage = new FileSystemDocumentStorage(_archiveDirectory);
        var documents = new SqliteDocumentRepository(_connectionFactory, _clock);
        var service = new DocumentArchiveService(documents, storage, suppliers, _clock);
        var sourcePath = Path.Combine(_incomingDirectory, "invoice.pdf");
        await File.WriteAllTextAsync(sourcePath, "Synthetic PDF bytes used only by the integration test.");

        var first = await service.ImportAsync(new ImportDocumentRequest(
            sourcePath,
            DocumentType.Invoice,
            new DateOnly(2026, 8, 25),
            "Supplier portal",
            "Integration test",
            supplier.Id));
        var second = await service.ImportAsync(new ImportDocumentRequest(
            sourcePath,
            DocumentType.Invoice,
            new DateOnly(2026, 8, 25),
            "Supplier portal",
            "Integration test",
            supplier.Id));
        var integrity = await service.VerifyIntegrityAsync(first.Document.Id);

        Assert.False(first.WasAlreadyArchived);
        Assert.True(first.LinkCreated);
        Assert.True(second.WasAlreadyArchived);
        Assert.False(second.LinkCreated);
        Assert.Equal(first.Document.Id, second.Document.Id);
        Assert.Equal(DocumentIntegrityState.Intact, integrity.State);
        Assert.True(File.Exists(integrity.AbsolutePath));
        Assert.Single(await documents.SearchAsync(new DocumentSearchCriteria(null, null, supplier.Id)));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (!Directory.Exists(_directory))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(_directory, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(_directory, recursive: true);
    }

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow) => UtcNow = utcNow;
        public DateTimeOffset UtcNow { get; }
    }
}
