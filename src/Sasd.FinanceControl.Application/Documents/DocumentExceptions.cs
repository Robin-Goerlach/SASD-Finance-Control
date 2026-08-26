namespace Sasd.FinanceControl.Application.Documents;

/// <summary>Raised when requested archive metadata does not exist.</summary>
public sealed class DocumentNotFoundException : Exception
{
    public DocumentNotFoundException(string message) : base(message) { }
}

/// <summary>Raised when source input cannot safely be imported.</summary>
public sealed class DocumentSourceFileException : Exception
{
    public DocumentSourceFileException(string message) : base(message) { }
    public DocumentSourceFileException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Raised by persistence when the unique content hash proves that another
/// record already represents the same bytes.
/// </summary>
public sealed class DuplicateDocumentContentException : Exception
{
    public DuplicateDocumentContentException(string sha256Hash, Exception? innerException = null)
        : base("The document content is already archived.", innerException)
    {
        Sha256Hash = sha256Hash;
    }

    /// <summary>Gets the duplicate content digest.</summary>
    public string Sha256Hash { get; }
}

/// <summary>Raised when an archived file is missing or no longer matches its hash.</summary>
public sealed class DocumentIntegrityException : Exception
{
    public DocumentIntegrityException(string message) : base(message) { }
}
