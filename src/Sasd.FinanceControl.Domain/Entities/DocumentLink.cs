namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Creates an append-only semantic relationship between an archived document
/// and another business object.
/// </summary>
public sealed class DocumentLink
{
    private DocumentLink(
        Guid id,
        Guid documentId,
        DocumentLinkTargetType targetType,
        Guid targetId,
        DateTimeOffset createdAtUtc)
    {
        Id = id == Guid.Empty ? throw new ArgumentException("A link id is required.", nameof(id)) : id;
        DocumentId = documentId == Guid.Empty
            ? throw new ArgumentException("A document id is required.", nameof(documentId))
            : documentId;
        TargetType = Enum.IsDefined(typeof(DocumentLinkTargetType), targetType)
            ? targetType
            : throw new ArgumentOutOfRangeException(nameof(targetType), targetType, "Unknown link target type.");
        TargetId = targetId == Guid.Empty
            ? throw new ArgumentException("A link target id is required.", nameof(targetId))
            : targetId;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
    }

    /// <summary>Gets the stable link identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets the archived document identifier.</summary>
    public Guid DocumentId { get; }

    /// <summary>Gets the semantic target type.</summary>
    public DocumentLinkTargetType TargetType { get; }

    /// <summary>Gets the identifier inside the target bounded context.</summary>
    public Guid TargetId { get; }

    /// <summary>Gets the UTC timestamp at which the relationship was created.</summary>
    public DateTimeOffset CreatedAtUtc { get; }

    /// <summary>Creates a new append-only document link.</summary>
    public static DocumentLink Create(
        Guid documentId,
        DocumentLinkTargetType targetType,
        Guid targetId,
        DateTimeOffset createdAtUtc)
        => new(Guid.NewGuid(), documentId, targetType, targetId, createdAtUtc);

    /// <summary>Restores a persisted document link.</summary>
    public static DocumentLink Restore(
        Guid id,
        Guid documentId,
        DocumentLinkTargetType targetType,
        Guid targetId,
        DateTimeOffset createdAtUtc)
        => new(id, documentId, targetType, targetId, createdAtUtc);
}
