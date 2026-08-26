namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents a calculated payment expectation for a contract.
/// </summary>
/// <remarks>
/// Milestone 6 deliberately models this as a projection instead of persisted
/// accounting truth. The bank statement remains the source of truth for actual
/// cash movements. A later reconciliation milestone can promote matching rules
/// to explicit persisted relationships without rewriting imported bank data.
/// </remarks>
public sealed record ExpectedContractPayment(
    DateOnly DueDate,
    decimal Amount,
    string CurrencyCode,
    int SequenceNumber);
