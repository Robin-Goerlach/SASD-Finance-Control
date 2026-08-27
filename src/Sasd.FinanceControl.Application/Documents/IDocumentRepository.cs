using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Documents;

/// <summary>
/// Persistence boundary for document metadata and semantic links.
/// </summary>
public interface IDocumentRepository
{
    /// <summary>Adds document metadata and initial links in one database transaction.</summary>
    Task AddAsync(
        ArchivedDocument document,
        IReadOnlyCollection<DocumentLink> initialLinks,
        CancellationToken cancellationToken = default);

    /// <summary>Updates descriptive metadata without changing file identity.</summary>
    Task UpdateMetadataAsync(
        ArchivedDocument document,
        CancellationToken cancellationToken = default);

    /// <summary>Gets one document by technical id.</summary>
    Task<ArchivedDocument?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Gets one document by its content digest.</summary>
    Task<ArchivedDocument?> GetBySha256Async(string sha256Hash, CancellationToken cancellationToken = default);

    /// <summary>Searches document metadata and optional supplier links.</summary>
    Task<IReadOnlyList<ArchivedDocument>> SearchAsync(
        DocumentSearchCriteria criteria,
        CancellationToken cancellationToken = default);

    /// <summary>Adds a link when the same semantic relationship does not exist yet.</summary>
    Task<bool> AddLinkIfMissingAsync(DocumentLink link, CancellationToken cancellationToken = default);

    /// <summary>Gets all links for an archived document.</summary>
    Task<IReadOnlyList<DocumentLink>> GetLinksAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all document links that point to one business object.
    /// </summary>
    /// <remarks>
    /// The default implementation intentionally returns an empty result. This keeps lightweight
    /// in-memory test doubles from older milestones source-compatible while production repositories
    /// can provide the real query implementation. The SQLite repository overrides this method.
    /// </remarks>
    Task<IReadOnlyList<DocumentLink>> GetLinksByTargetAsync(
        DocumentLinkTargetType targetType,
        Guid targetId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<DocumentLink>>(Array.Empty<DocumentLink>());
}
