namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Stores the mutable business interpretation of one immutable bank transaction.
/// </summary>
/// <remarks>
/// The imported <see cref="BankTransaction"/> remains the single point of truth
/// for the cash movement. Supplier/category assignments, review status and notes
/// live in this separate entity and can therefore evolve without rewriting bank
/// source data.
/// </remarks>
public sealed class PaymentAssignment
{
    private const int MaxNoteLength = 2000;

    private PaymentAssignment(
        int bankTransactionId,
        Guid? supplierId,
        Guid? categoryId,
        PaymentResolutionStatus resolutionStatus,
        string? note,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc)
    {
        if (bankTransactionId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(bankTransactionId),
                "A persisted bank-transaction id greater than zero is required.");
        }

        BankTransactionId = bankTransactionId;
        CreatedAtUtc = createdAtUtc;
        Apply(supplierId, categoryId, resolutionStatus, note, updatedAtUtc);

        if (UpdatedAtUtc < CreatedAtUtc)
        {
            throw new ArgumentException(
                "The update timestamp cannot be earlier than the creation timestamp.",
                nameof(updatedAtUtc));
        }
    }

    /// <summary>Gets the immutable transaction this interpretation belongs to.</summary>
    public int BankTransactionId { get; }

    /// <summary>Gets the optional supplier assigned to the payment.</summary>
    public Guid? SupplierId { get; private set; }

    /// <summary>Gets the optional financial category assigned to the payment.</summary>
    public Guid? CategoryId { get; private set; }

    /// <summary>Gets the current human review state.</summary>
    public PaymentResolutionStatus ResolutionStatus { get; private set; }

    /// <summary>Gets an optional internal clarification note.</summary>
    public string? Note { get; private set; }

    /// <summary>Gets when the assignment row was first created.</summary>
    public DateTimeOffset CreatedAtUtc { get; }

    /// <summary>Gets when the mutable interpretation was last changed.</summary>
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    /// <summary>Creates the first interpretation for an imported transaction.</summary>
    public static PaymentAssignment Create(
        int bankTransactionId,
        Guid? supplierId,
        Guid? categoryId,
        PaymentResolutionStatus resolutionStatus,
        string? note,
        DateTimeOffset nowUtc)
        => new(
            bankTransactionId,
            supplierId,
            categoryId,
            resolutionStatus,
            note,
            nowUtc,
            nowUtc);

    /// <summary>Restores a persisted assignment while reapplying domain invariants.</summary>
    public static PaymentAssignment Restore(
        int bankTransactionId,
        Guid? supplierId,
        Guid? categoryId,
        PaymentResolutionStatus resolutionStatus,
        string? note,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc)
        => new(
            bankTransactionId,
            supplierId,
            categoryId,
            resolutionStatus,
            note,
            createdAtUtc,
            updatedAtUtc);

    /// <summary>
    /// Changes only the business interpretation; the linked bank transaction is
    /// intentionally not editable through this aggregate.
    /// </summary>
    public void Update(
        Guid? supplierId,
        Guid? categoryId,
        PaymentResolutionStatus resolutionStatus,
        string? note,
        DateTimeOffset updatedAtUtc)
    {
        if (updatedAtUtc < CreatedAtUtc)
        {
            throw new ArgumentException(
                "The update timestamp cannot be earlier than the creation timestamp.",
                nameof(updatedAtUtc));
        }

        Apply(supplierId, categoryId, resolutionStatus, note, updatedAtUtc);
    }

    private void Apply(
        Guid? supplierId,
        Guid? categoryId,
        PaymentResolutionStatus resolutionStatus,
        string? note,
        DateTimeOffset updatedAtUtc)
    {
        ValidateOptionalId(supplierId, nameof(supplierId));
        ValidateOptionalId(categoryId, nameof(categoryId));

        if (!Enum.IsDefined(resolutionStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(resolutionStatus));
        }

        // "Resolved" is an explicit business assertion. Requiring at least one
        // classification prevents an accidental click from hiding an entirely
        // unexplained transaction from the unresolved-payments view.
        if (resolutionStatus == PaymentResolutionStatus.Resolved &&
            supplierId is null &&
            categoryId is null)
        {
            throw new ArgumentException(
                "A resolved payment needs at least a supplier or a category.",
                nameof(resolutionStatus));
        }

        // Ignored is intentionally distinct from classified. Keeping these
        // fields empty makes later reporting semantics unambiguous.
        if (resolutionStatus == PaymentResolutionStatus.Ignored &&
            (supplierId is not null || categoryId is not null))
        {
            throw new ArgumentException(
                "An ignored payment cannot carry supplier or category assignments.",
                nameof(resolutionStatus));
        }

        SupplierId = supplierId;
        CategoryId = categoryId;
        ResolutionStatus = resolutionStatus;
        Note = NormalizeNote(note);
        UpdatedAtUtc = updatedAtUtc;
    }

    private static void ValidateOptionalId(Guid? value, string parameterName)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("An empty identifier is not valid.", parameterName);
        }
    }

    private static string? NormalizeNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return null;
        }

        var normalized = note.Trim();
        if (normalized.Length > MaxNoteLength)
        {
            throw new ArgumentException(
                $"The clarification note may not exceed {MaxNoteLength} characters.",
                nameof(note));
        }

        return normalized;
    }
}
