using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Payments;

/// <summary>
/// Persistence port for mutable payment interpretations stored separately from
/// immutable bank-source data.
/// </summary>
public interface IPaymentAssignmentRepository
{
    /// <summary>Returns an assignment row when one already exists.</summary>
    Task<PaymentAssignment?> GetByTransactionIdAsync(
        int bankTransactionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Inserts or updates one assignment. Implementations must never modify the
    /// corresponding row in <c>bank_transactions</c>.
    /// </summary>
    Task UpsertAsync(
        PaymentAssignment assignment,
        CancellationToken cancellationToken = default);

    /// <summary>Reads one transaction together with its optional interpretation.</summary>
    Task<PaymentAssignmentDetails?> GetDetailsAsync(
        int bankTransactionId,
        CancellationToken cancellationToken = default);

    /// <summary>Searches the clarification work queue including unassigned transactions.</summary>
    Task<IReadOnlyList<PaymentAssignmentListItem>> SearchAsync(
        PaymentAssignmentSearchCriteria criteria,
        CancellationToken cancellationToken = default);
}
