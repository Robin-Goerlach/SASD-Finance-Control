using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Payments;

/// <summary>Search criteria for the payment-assignment work queue.</summary>
public sealed record PaymentAssignmentSearchCriteria(
    Guid? BankAccountId,
    DateOnly? From,
    DateOnly? To,
    string? SearchText,
    string? Direction,
    PaymentResolutionStatus? ResolutionStatus);

/// <summary>Input used when saving the business interpretation of a transaction.</summary>
public sealed record SavePaymentAssignmentRequest(
    int BankTransactionId,
    Guid? SupplierId,
    Guid? CategoryId,
    PaymentResolutionStatus ResolutionStatus,
    string? Note);

/// <summary>List projection used by the payment clarification work queue.</summary>
public sealed record PaymentAssignmentListItem(
    int BankTransactionId,
    Guid BankAccountId,
    string BankAccountDisplayName,
    DateOnly BookingDate,
    DateOnly? ValueDate,
    decimal Amount,
    string CurrencyCode,
    string Direction,
    string RawDescription,
    string? CounterpartyName,
    string? CounterpartyIban,
    bool IsReversal,
    Guid? SupplierId,
    string? SupplierNumber,
    string? SupplierName,
    Guid? CategoryId,
    string? CategoryName,
    PaymentResolutionStatus ResolutionStatus,
    string? Note,
    DateTimeOffset? AssignmentUpdatedAtUtc);

/// <summary>Complete projection used by the assignment editor.</summary>
public sealed record PaymentAssignmentDetails(
    int BankTransactionId,
    Guid BankAccountId,
    string BankAccountDisplayName,
    DateOnly BookingDate,
    DateOnly? ValueDate,
    decimal Amount,
    string CurrencyCode,
    string Direction,
    string RawDescription,
    string? CounterpartyName,
    string? CounterpartyIban,
    string? MandateReference,
    string? EndToEndId,
    string? BankReference,
    bool IsReversal,
    Guid? SupplierId,
    string? SupplierNumber,
    string? SupplierName,
    Guid? CategoryId,
    string? CategoryName,
    PaymentResolutionStatus ResolutionStatus,
    string? Note,
    DateTimeOffset? AssignmentCreatedAtUtc,
    DateTimeOffset? AssignmentUpdatedAtUtc)
{
    /// <summary>Gets whether a mutable assignment row has already been persisted.</summary>
    public bool HasPersistedAssignment => AssignmentCreatedAtUtc is not null;
}

/// <summary>Small aggregate used for the work-queue status summary.</summary>
public sealed record PaymentAssignmentStatistics(
    int TotalCount,
    int UnresolvedCount,
    int ResolvedCount,
    int IgnoredCount)
{
    /// <summary>Builds statistics from one already-loaded search result.</summary>
    public static PaymentAssignmentStatistics From(IReadOnlyCollection<PaymentAssignmentListItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return new PaymentAssignmentStatistics(
            items.Count,
            items.Count(item => item.ResolutionStatus == PaymentResolutionStatus.Unresolved),
            items.Count(item => item.ResolutionStatus == PaymentResolutionStatus.Resolved),
            items.Count(item => item.ResolutionStatus == PaymentResolutionStatus.Ignored));
    }
}
