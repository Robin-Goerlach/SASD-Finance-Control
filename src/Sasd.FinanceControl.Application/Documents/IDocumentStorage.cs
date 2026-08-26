using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Documents;

/// <summary>
/// File-system independent boundary for content hashing, immutable storage and
/// later integrity verification.
/// </summary>
public interface IDocumentStorage
{
    /// <summary>Inspects a source file and calculates its stable SHA-256 digest.</summary>
    Task<DocumentFileInspection> InspectSourceAsync(
        string sourceFilePath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies an inspected source into the managed content-addressed archive.
    /// Existing identical content is reused instead of overwritten.
    /// </summary>
    Task<StoredDocumentFile> StoreImmutableAsync(
        DocumentFileInspection inspection,
        CancellationToken cancellationToken = default);

    /// <summary>Verifies that stored bytes still match the database metadata.</summary>
    Task<DocumentStorageVerification> VerifyIntegrityAsync(
        ArchivedDocument document,
        CancellationToken cancellationToken = default);

    /// <summary>Resolves a validated archive-relative path to an absolute path.</summary>
    string ResolveAbsolutePath(string relativeStoragePath);
}
