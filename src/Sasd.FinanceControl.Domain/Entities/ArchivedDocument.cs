namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents metadata for an immutable file stored in the managed document
/// archive.
/// </summary>
/// <remarks>
/// File identity is defined by the SHA-256 digest and the archive path. Those
/// properties never change after creation. Descriptive metadata may be corrected
/// later without altering the archived bytes.
/// </remarks>
public sealed class ArchivedDocument
{
    private const int MaxFileNameLength = 255;
    private const int MaxMimeTypeLength = 200;
    private const int MaxStoragePathLength = 1024;
    private const int MaxSourceLength = 500;
    private const int MaxNotesLength = 4000;

    private ArchivedDocument(
        Guid id,
        DocumentType documentType,
        string originalFileName,
        string storedFileName,
        string mimeType,
        long fileSize,
        string sha256Hash,
        string relativeStoragePath,
        DateOnly? documentDate,
        string? source,
        string? notes,
        bool isImmutable,
        DateTimeOffset importedAtUtc)
    {
        Id = id == Guid.Empty
            ? throw new ArgumentException("A document id is required.", nameof(id))
            : id;
        DocumentType = ValidateDocumentType(documentType);
        OriginalFileName = NormalizeFileName(originalFileName, nameof(originalFileName));
        StoredFileName = NormalizeFileName(storedFileName, nameof(storedFileName));
        MimeType = NormalizeRequired(mimeType, MaxMimeTypeLength, nameof(mimeType));
        FileSize = fileSize > 0
            ? fileSize
            : throw new ArgumentOutOfRangeException(nameof(fileSize), "A document file must not be empty.");
        Sha256Hash = NormalizeSha256(sha256Hash);
        RelativeStoragePath = NormalizeRelativeStoragePath(relativeStoragePath);
        DocumentDate = documentDate;
        Source = NormalizeOptional(source, MaxSourceLength, nameof(source));
        Notes = NormalizeOptional(notes, MaxNotesLength, nameof(notes));
        IsImmutable = isImmutable
            ? true
            : throw new ArgumentException("Archived document files must be immutable.", nameof(isImmutable));
        ImportedAtUtc = importedAtUtc.ToUniversalTime();
    }

    /// <summary>Gets the stable technical identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets the broad business document classification.</summary>
    public DocumentType DocumentType { get; private set; }

    /// <summary>Gets the file name supplied by the user at import time.</summary>
    public string OriginalFileName { get; }

    /// <summary>Gets the managed, content-addressed archive file name.</summary>
    public string StoredFileName { get; }

    /// <summary>Gets the media type inferred from the original extension.</summary>
    public string MimeType { get; }

    /// <summary>Gets the exact number of archived bytes.</summary>
    public long FileSize { get; }

    /// <summary>Gets the normalized lower-case SHA-256 digest.</summary>
    public string Sha256Hash { get; }

    /// <summary>Gets the path relative to the configured archive root.</summary>
    public string RelativeStoragePath { get; }

    /// <summary>Gets the business document date, when known.</summary>
    public DateOnly? DocumentDate { get; private set; }

    /// <summary>Gets a human-readable source, e.g. e-mail or supplier portal.</summary>
    public string? Source { get; private set; }

    /// <summary>Gets internal notes that do not modify the original file.</summary>
    public string? Notes { get; private set; }

    /// <summary>Gets whether the file content is protected as immutable.</summary>
    public bool IsImmutable { get; }

    /// <summary>Gets the UTC timestamp at which the file entered the archive.</summary>
    public DateTimeOffset ImportedAtUtc { get; }

    /// <summary>Creates metadata for a newly archived file.</summary>
    public static ArchivedDocument Create(
        DocumentType documentType,
        string originalFileName,
        string storedFileName,
        string mimeType,
        long fileSize,
        string sha256Hash,
        string relativeStoragePath,
        DateOnly? documentDate,
        string? source,
        string? notes,
        DateTimeOffset importedAtUtc)
        => new(
            Guid.NewGuid(),
            documentType,
            originalFileName,
            storedFileName,
            mimeType,
            fileSize,
            sha256Hash,
            relativeStoragePath,
            documentDate,
            source,
            notes,
            isImmutable: true,
            importedAtUtc);

    /// <summary>Restores archived document metadata from persistence.</summary>
    public static ArchivedDocument Restore(
        Guid id,
        DocumentType documentType,
        string originalFileName,
        string storedFileName,
        string mimeType,
        long fileSize,
        string sha256Hash,
        string relativeStoragePath,
        DateOnly? documentDate,
        string? source,
        string? notes,
        bool isImmutable,
        DateTimeOffset importedAtUtc)
        => new(
            id,
            documentType,
            originalFileName,
            storedFileName,
            mimeType,
            fileSize,
            sha256Hash,
            relativeStoragePath,
            documentDate,
            source,
            notes,
            isImmutable,
            importedAtUtc);

    /// <summary>
    /// Corrects descriptive metadata while leaving the immutable file identity
    /// untouched.
    /// </summary>
    public void UpdateMetadata(
        DocumentType documentType,
        DateOnly? documentDate,
        string? source,
        string? notes)
    {
        DocumentType = ValidateDocumentType(documentType);
        DocumentDate = documentDate;
        Source = NormalizeOptional(source, MaxSourceLength, nameof(source));
        Notes = NormalizeOptional(notes, MaxNotesLength, nameof(notes));
    }

    private static DocumentType ValidateDocumentType(DocumentType documentType)
    {
        if (!Enum.IsDefined(typeof(DocumentType), documentType))
        {
            throw new ArgumentOutOfRangeException(nameof(documentType), documentType, "Unknown document type.");
        }

        return documentType;
    }

    private static string NormalizeFileName(string value, string parameterName)
    {
        var normalized = NormalizeRequired(value, MaxFileNameLength, parameterName);
        if (normalized.IndexOfAny(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }) >= 0)
        {
            throw new ArgumentException("A file name must not contain directory separators.", parameterName);
        }

        return normalized;
    }

    private static string NormalizeSha256(string value)
    {
        var normalized = NormalizeRequired(value, 64, nameof(value)).ToLowerInvariant();
        if (normalized.Length != 64 || normalized.Any(character => !Uri.IsHexDigit(character)))
        {
            throw new ArgumentException("A SHA-256 digest must contain exactly 64 hexadecimal characters.", nameof(value));
        }

        return normalized;
    }

    private static string NormalizeRelativeStoragePath(string value)
    {
        var normalized = NormalizeRequired(value, MaxStoragePathLength, nameof(value))
            .Replace('\\', '/');

        if (Path.IsPathRooted(normalized)
            || normalized.Split('/', StringSplitOptions.RemoveEmptyEntries).Any(segment => segment == ".."))
        {
            throw new ArgumentException("The storage path must stay relative to the archive root.", nameof(value));
        }

        return normalized;
    }

    private static string NormalizeRequired(string value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"The value may not exceed {maxLength} characters.", parameterName);
        }

        return normalized;
    }

    private static string? NormalizeOptional(string? value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"The value may not exceed {maxLength} characters.", parameterName);
        }

        return normalized;
    }
}
