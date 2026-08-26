using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Documents;

/// <summary>
/// Coordinates document import, metadata lookup, semantic links and integrity
/// verification without depending on WinForms or concrete file-system/SQLite
/// implementations.
/// </summary>
public sealed class DocumentArchiveService
{
    private readonly IDocumentRepository _documents;
    private readonly IDocumentStorage _storage;
    private readonly ISupplierRepository _suppliers;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the archive application service.</summary>
    public DocumentArchiveService(
        IDocumentRepository documents,
        IDocumentStorage storage,
        ISupplierRepository suppliers,
        IApplicationClock clock)
    {
        _documents = documents;
        _storage = storage;
        _suppliers = suppliers;
        _clock = clock;
    }

    /// <summary>
    /// Imports a file into the managed immutable archive.
    /// </summary>
    /// <remarks>
    /// Duplicate bytes are detected by SHA-256 and reuse the existing document
    /// record. A new supplier link may still be appended to that existing
    /// document, which is why duplicate content is not treated as an error.
    /// </remarks>
    public async Task<DocumentImportResult> ImportAsync(
        ImportDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.SupplierId is Guid supplierId)
        {
            await EnsureSupplierExistsAsync(supplierId, cancellationToken).ConfigureAwait(false);
        }

        var inspection = await _storage
            .InspectSourceAsync(request.SourceFilePath, cancellationToken)
            .ConfigureAwait(false);

        var existing = await _documents
            .GetBySha256Async(inspection.Sha256Hash, cancellationToken)
            .ConfigureAwait(false);

        if (existing is not null)
        {
            var linkCreated = await AddOptionalSupplierLinkAsync(
                existing.Id,
                request.SupplierId,
                cancellationToken).ConfigureAwait(false);

            return new DocumentImportResult(
                await GetDetailsAsync(existing.Id, cancellationToken).ConfigureAwait(false),
                WasAlreadyArchived: true,
                LinkCreated: linkCreated);
        }

        var stored = await _storage
            .StoreImmutableAsync(inspection, cancellationToken)
            .ConfigureAwait(false);

        var document = ArchivedDocument.Create(
            request.DocumentType,
            inspection.OriginalFileName,
            stored.StoredFileName,
            inspection.MimeType,
            inspection.FileSize,
            inspection.Sha256Hash,
            stored.RelativeStoragePath,
            request.DocumentDate,
            request.Source,
            request.Notes,
            _clock.UtcNow);

        var initialLinks = new List<DocumentLink>();
        if (request.SupplierId is Guid initialSupplierId)
        {
            initialLinks.Add(DocumentLink.Create(
                document.Id,
                DocumentLinkTargetType.Supplier,
                initialSupplierId,
                _clock.UtcNow));
        }

        try
        {
            await _documents.AddAsync(document, initialLinks, cancellationToken).ConfigureAwait(false);
        }
        catch (DuplicateDocumentContentException)
        {
            // Single-instance mode makes this unlikely, but a database-level
            // race-safe fallback keeps imports correct for future multi-process
            // tools or tests. Content-addressed storage is safe to reuse.
            var concurrentExisting = await _documents
                .GetBySha256Async(inspection.Sha256Hash, cancellationToken)
                .ConfigureAwait(false);

            if (concurrentExisting is null)
            {
                throw;
            }

            var linkCreated = await AddOptionalSupplierLinkAsync(
                concurrentExisting.Id,
                request.SupplierId,
                cancellationToken).ConfigureAwait(false);

            return new DocumentImportResult(
                await GetDetailsAsync(concurrentExisting.Id, cancellationToken).ConfigureAwait(false),
                WasAlreadyArchived: true,
                LinkCreated: linkCreated);
        }

        return new DocumentImportResult(
            await GetDetailsAsync(document.Id, cancellationToken).ConfigureAwait(false),
            WasAlreadyArchived: false,
            LinkCreated: initialLinks.Count > 0);
    }

    /// <summary>Searches archived documents.</summary>
    public async Task<IReadOnlyList<DocumentListItem>> SearchAsync(
        DocumentSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        var items = await _documents.SearchAsync(criteria, cancellationToken).ConfigureAwait(false);
        return items.Select(MapListItem).ToArray();
    }

    /// <summary>Gets complete metadata and human-readable link information.</summary>
    public async Task<DocumentDetails> GetDetailsAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var document = await RequireDocumentAsync(documentId, cancellationToken).ConfigureAwait(false);
        var links = await _documents.GetLinksAsync(documentId, cancellationToken).ConfigureAwait(false);
        var linkInfos = new List<DocumentLinkInfo>(links.Count);

        foreach (var link in links)
        {
            linkInfos.Add(new DocumentLinkInfo(
                link.Id,
                link.TargetType,
                link.TargetId,
                await ResolveTargetDisplayNameAsync(link, cancellationToken).ConfigureAwait(false),
                link.CreatedAtUtc));
        }

        return MapDetails(document, linkInfos);
    }

    /// <summary>Corrects descriptive metadata while retaining file identity.</summary>
    public async Task<DocumentDetails> UpdateMetadataAsync(
        UpdateDocumentMetadataRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var document = await RequireDocumentAsync(request.DocumentId, cancellationToken).ConfigureAwait(false);
        document.UpdateMetadata(request.DocumentType, request.DocumentDate, request.Source, request.Notes);
        await _documents.UpdateMetadataAsync(document, cancellationToken).ConfigureAwait(false);
        return await GetDetailsAsync(document.Id, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Adds an append-only relationship to an existing supplier.</summary>
    public async Task<bool> AddSupplierLinkAsync(
        Guid documentId,
        Guid supplierId,
        CancellationToken cancellationToken = default)
    {
        _ = await RequireDocumentAsync(documentId, cancellationToken).ConfigureAwait(false);
        await EnsureSupplierExistsAsync(supplierId, cancellationToken).ConfigureAwait(false);

        return await _documents.AddLinkIfMissingAsync(
            DocumentLink.Create(
                documentId,
                DocumentLinkTargetType.Supplier,
                supplierId,
                _clock.UtcNow),
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Checks whether archive bytes still match their recorded digest.</summary>
    public async Task<DocumentIntegrityResult> VerifyIntegrityAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var document = await RequireDocumentAsync(documentId, cancellationToken).ConfigureAwait(false);
        var verification = await _storage.VerifyIntegrityAsync(document, cancellationToken).ConfigureAwait(false);

        var message = verification.State switch
        {
            DocumentIntegrityState.Intact => "Die archivierte Datei stimmt mit Größe und SHA-256-Hash überein.",
            DocumentIntegrityState.Missing => "Die archivierte Datei fehlt am erwarteten Speicherort.",
            DocumentIntegrityState.Modified => "Die archivierte Datei wurde verändert oder beschädigt.",
            _ => throw new ArgumentOutOfRangeException(nameof(verification.State)),
        };

        return new DocumentIntegrityResult(document.Id, verification.State, message, verification.AbsolutePath);
    }

    /// <summary>
    /// Resolves the file path only after a successful integrity check, so the UI
    /// does not silently open altered archive content.
    /// </summary>
    public async Task<string> GetVerifiedOpenPathAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var verification = await VerifyIntegrityAsync(documentId, cancellationToken).ConfigureAwait(false);
        if (verification.State != DocumentIntegrityState.Intact)
        {
            throw new DocumentIntegrityException(verification.Message);
        }

        return verification.AbsolutePath;
    }

    private async Task<ArchivedDocument> RequireDocumentAsync(
        Guid documentId,
        CancellationToken cancellationToken)
        => await _documents.GetByIdAsync(documentId, cancellationToken).ConfigureAwait(false)
           ?? throw new DocumentNotFoundException("Das Dokument wurde nicht gefunden.");

    private async Task EnsureSupplierExistsAsync(Guid supplierId, CancellationToken cancellationToken)
    {
        var supplier = await _suppliers.GetByIdAsync(supplierId, cancellationToken).ConfigureAwait(false);
        if (supplier is null)
        {
            throw new ArgumentException("Der ausgewählte Lieferant existiert nicht.", nameof(supplierId));
        }
    }

    private async Task<bool> AddOptionalSupplierLinkAsync(
        Guid documentId,
        Guid? supplierId,
        CancellationToken cancellationToken)
    {
        if (supplierId is not Guid id)
        {
            return false;
        }

        return await _documents.AddLinkIfMissingAsync(
            DocumentLink.Create(documentId, DocumentLinkTargetType.Supplier, id, _clock.UtcNow),
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<string> ResolveTargetDisplayNameAsync(
        DocumentLink link,
        CancellationToken cancellationToken)
    {
        if (link.TargetType == DocumentLinkTargetType.Supplier)
        {
            var supplier = await _suppliers.GetByIdAsync(link.TargetId, cancellationToken).ConfigureAwait(false);
            return supplier is null
                ? $"Gelöschter/unbekannter Lieferant ({link.TargetId:D})"
                : $"{supplier.SupplierNumber} – {supplier.SupplierName}";
        }

        return $"{link.TargetType} – {link.TargetId:D}";
    }

    private static DocumentListItem MapListItem(ArchivedDocument document)
        => new(
            document.Id,
            document.DocumentType,
            document.OriginalFileName,
            document.MimeType,
            document.FileSize,
            document.Sha256Hash,
            document.DocumentDate,
            document.Source,
            document.ImportedAtUtc);

    private static DocumentDetails MapDetails(
        ArchivedDocument document,
        IReadOnlyList<DocumentLinkInfo> links)
        => new(
            document.Id,
            document.DocumentType,
            document.OriginalFileName,
            document.StoredFileName,
            document.MimeType,
            document.FileSize,
            document.Sha256Hash,
            document.RelativeStoragePath,
            document.DocumentDate,
            document.Source,
            document.Notes,
            document.IsImmutable,
            document.ImportedAtUtc,
            links);
}
