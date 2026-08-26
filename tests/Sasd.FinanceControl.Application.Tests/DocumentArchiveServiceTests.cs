using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Application.Tests;

public sealed class DocumentArchiveServiceTests
{
    private static readonly string HashA = new string('a', 64);

    [Fact]
    public async Task ImportAsync_NewDocument_StoresPersistsAndLinksSupplier()
    {
        var supplier = Supplier.Create("SUP-000001", "Example GmbH", "Hosting");
        var documents = new InMemoryDocumentRepository();
        var storage = new FakeDocumentStorage(HashA);
        var service = CreateService(documents, storage, supplier);

        var result = await service.ImportAsync(new ImportDocumentRequest(
            "C:/incoming/invoice.pdf",
            DocumentType.Invoice,
            new DateOnly(2026, 8, 25),
            "Portal",
            null,
            supplier.Id));

        Assert.False(result.WasAlreadyArchived);
        Assert.True(result.LinkCreated);
        Assert.Equal(1, storage.StoreCalls);
        Assert.Single(documents.Documents);
        Assert.Single(documents.Links);
        Assert.Equal(supplier.Id, documents.Links[0].TargetId);
        Assert.Equal(HashA, result.Document.Sha256Hash);
    }

    [Fact]
    public async Task ImportAsync_DuplicateContent_ReusesExistingBytesAndAddsMissingLink()
    {
        var supplier = Supplier.Create("SUP-000001", "Example GmbH", "Hosting");
        var documents = new InMemoryDocumentRepository();
        var existing = CreateDocument(HashA);
        documents.Documents.Add(existing);
        var storage = new FakeDocumentStorage(HashA);
        var service = CreateService(documents, storage, supplier);

        var result = await service.ImportAsync(new ImportDocumentRequest(
            "C:/incoming/duplicate.pdf",
            DocumentType.Invoice,
            null,
            null,
            null,
            supplier.Id));

        Assert.True(result.WasAlreadyArchived);
        Assert.True(result.LinkCreated);
        Assert.Equal(0, storage.StoreCalls);
        Assert.Single(documents.Documents);
        Assert.Single(documents.Links);
        Assert.Equal(existing.Id, result.Document.Id);
    }

    [Fact]
    public async Task GetVerifiedOpenPathAsync_ModifiedArchive_ThrowsIntegrityException()
    {
        var documents = new InMemoryDocumentRepository();
        var existing = CreateDocument(HashA);
        documents.Documents.Add(existing);
        var storage = new FakeDocumentStorage(HashA)
        {
            IntegrityState = DocumentIntegrityState.Modified,
        };
        var service = CreateService(documents, storage, supplier: null);

        var action = () => service.GetVerifiedOpenPathAsync(existing.Id);

        await Assert.ThrowsAsync<DocumentIntegrityException>(action);
    }

    private static DocumentArchiveService CreateService(
        InMemoryDocumentRepository documents,
        FakeDocumentStorage storage,
        Supplier? supplier)
        => new(
            documents,
            storage,
            new InMemorySupplierRepository(supplier),
            new FakeClock(new DateTimeOffset(2026, 8, 26, 5, 0, 0, TimeSpan.Zero)));

    private static ArchivedDocument CreateDocument(string hash)
        => ArchivedDocument.Create(
            DocumentType.Invoice,
            "invoice.pdf",
            hash + ".pdf",
            "application/pdf",
            10,
            hash,
            $"{hash[..2]}/{hash.Substring(2, 2)}/{hash}.pdf",
            null,
            null,
            null,
            new DateTimeOffset(2026, 8, 26, 5, 0, 0, TimeSpan.Zero));

    private sealed class InMemoryDocumentRepository : IDocumentRepository
    {
        public List<ArchivedDocument> Documents { get; } = [];
        public List<DocumentLink> Links { get; } = [];

        public Task AddAsync(
            ArchivedDocument document,
            IReadOnlyCollection<DocumentLink> initialLinks,
            CancellationToken cancellationToken = default)
        {
            if (Documents.Any(item => item.Sha256Hash == document.Sha256Hash))
            {
                throw new DuplicateDocumentContentException(document.Sha256Hash);
            }

            Documents.Add(document);
            Links.AddRange(initialLinks);
            return Task.CompletedTask;
        }

        public Task UpdateMetadataAsync(ArchivedDocument document, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<ArchivedDocument?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(Documents.FirstOrDefault(item => item.Id == id));

        public Task<ArchivedDocument?> GetBySha256Async(string sha256Hash, CancellationToken cancellationToken = default)
            => Task.FromResult(Documents.FirstOrDefault(item => item.Sha256Hash == sha256Hash));

        public Task<IReadOnlyList<ArchivedDocument>> SearchAsync(
            DocumentSearchCriteria criteria,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ArchivedDocument>>(Documents.ToArray());

        public Task<bool> AddLinkIfMissingAsync(DocumentLink link, CancellationToken cancellationToken = default)
        {
            if (Links.Any(item => item.DocumentId == link.DocumentId
                                  && item.TargetType == link.TargetType
                                  && item.TargetId == link.TargetId))
            {
                return Task.FromResult(false);
            }

            Links.Add(link);
            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<DocumentLink>> GetLinksAsync(Guid documentId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<DocumentLink>>(Links.Where(item => item.DocumentId == documentId).ToArray());

        public Task<IReadOnlyList<DocumentLink>> GetLinksByTargetAsync(
            DocumentLinkTargetType targetType,
            Guid targetId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<DocumentLink>>(
                Links.Where(item => item.TargetType == targetType && item.TargetId == targetId).ToArray());
    }

    private sealed class FakeDocumentStorage : IDocumentStorage
    {
        private readonly string _hash;

        public FakeDocumentStorage(string hash)
        {
            _hash = hash;
        }

        public int StoreCalls { get; private set; }
        public DocumentIntegrityState IntegrityState { get; set; } = DocumentIntegrityState.Intact;

        public Task<DocumentFileInspection> InspectSourceAsync(
            string sourceFilePath,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new DocumentFileInspection(
                sourceFilePath,
                Path.GetFileName(sourceFilePath) ?? "document.pdf",
                "application/pdf",
                10,
                _hash,
                ".pdf"));

        public Task<StoredDocumentFile> StoreImmutableAsync(
            DocumentFileInspection inspection,
            CancellationToken cancellationToken = default)
        {
            StoreCalls++;
            return Task.FromResult(new StoredDocumentFile(
                inspection.Sha256Hash + ".pdf",
                $"{inspection.Sha256Hash[..2]}/{inspection.Sha256Hash.Substring(2, 2)}/{inspection.Sha256Hash}.pdf"));
        }

        public Task<DocumentStorageVerification> VerifyIntegrityAsync(
            ArchivedDocument document,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new DocumentStorageVerification(
                IntegrityState,
                "C:/archive/file.pdf",
                document.FileSize,
                IntegrityState == DocumentIntegrityState.Intact ? document.Sha256Hash : new string('f', 64)));

        public string ResolveAbsolutePath(string relativeStoragePath) => "C:/archive/file.pdf";
    }

    private sealed class InMemorySupplierRepository : ISupplierRepository
    {
        private readonly Supplier? _supplier;

        public InMemorySupplierRepository(Supplier? supplier)
        {
            _supplier = supplier;
        }

        public Task<string> ReserveNextSupplierNumberAsync(CancellationToken cancellationToken = default)
            => Task.FromResult("SUP-000001");

        public Task AddAsync(Supplier supplier, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task UpdateAsync(Supplier supplier, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<Supplier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_supplier?.Id == id ? _supplier : null);

        public Task<IReadOnlyList<Supplier>> SearchAsync(
            string? searchText,
            bool includeInactive,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Supplier>>(_supplier is null ? [] : [_supplier!]);
    }

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow) => UtcNow = utcNow;
        public DateTimeOffset UtcNow { get; }
    }
}
