using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Documents;

/// <summary>Input used to import a source file into the managed archive.</summary>
public sealed record ImportDocumentRequest(
    string SourceFilePath,
    DocumentType DocumentType,
    DateOnly? DocumentDate,
    string? Source,
    string? Notes,
    Guid? SupplierId);

/// <summary>Input used to correct descriptive document metadata.</summary>
public sealed record UpdateDocumentMetadataRequest(
    Guid DocumentId,
    DocumentType DocumentType,
    DateOnly? DocumentDate,
    string? Source,
    string? Notes);

/// <summary>Criteria used by the document archive search.</summary>
public sealed record DocumentSearchCriteria(
    string? SearchText,
    DocumentType? DocumentType,
    Guid? SupplierId);

/// <summary>Compact representation used by archive list views.</summary>
public sealed record DocumentListItem(
    Guid Id,
    DocumentType DocumentType,
    string OriginalFileName,
    string MimeType,
    long FileSize,
    string Sha256Hash,
    DateOnly? DocumentDate,
    string? Source,
    DateTimeOffset ImportedAtUtc);

/// <summary>Human-readable description of a document link.</summary>
public sealed record DocumentLinkInfo(
    Guid Id,
    DocumentLinkTargetType TargetType,
    Guid TargetId,
    string TargetDisplayName,
    DateTimeOffset CreatedAtUtc);

/// <summary>Complete archive metadata used by detail dialogs.</summary>
public sealed record DocumentDetails(
    Guid Id,
    DocumentType DocumentType,
    string OriginalFileName,
    string StoredFileName,
    string MimeType,
    long FileSize,
    string Sha256Hash,
    string RelativeStoragePath,
    DateOnly? DocumentDate,
    string? Source,
    string? Notes,
    bool IsImmutable,
    DateTimeOffset ImportedAtUtc,
    IReadOnlyList<DocumentLinkInfo> Links);

/// <summary>Result of an import attempt.</summary>
public sealed record DocumentImportResult(
    DocumentDetails Document,
    bool WasAlreadyArchived,
    bool LinkCreated);

/// <summary>Describes a source file after a stable SHA-256 inspection.</summary>
public sealed record DocumentFileInspection(
    string AbsoluteSourcePath,
    string OriginalFileName,
    string MimeType,
    long FileSize,
    string Sha256Hash,
    string Extension);

/// <summary>Describes the managed archive location of an imported file.</summary>
public sealed record StoredDocumentFile(
    string StoredFileName,
    string RelativeStoragePath);

/// <summary>Possible outcomes of an archive integrity verification.</summary>
public enum DocumentIntegrityState
{
    Intact = 0,
    Missing = 1,
    Modified = 2,
}

/// <summary>Raw integrity result produced by the storage implementation.</summary>
public sealed record DocumentStorageVerification(
    DocumentIntegrityState State,
    string AbsolutePath,
    long? ActualFileSize,
    string? ActualSha256Hash);

/// <summary>User-facing integrity verification result.</summary>
public sealed record DocumentIntegrityResult(
    Guid DocumentId,
    DocumentIntegrityState State,
    string Message,
    string AbsolutePath);
