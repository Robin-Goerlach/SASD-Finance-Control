namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Describes the review state of a bank transaction without changing the
/// immutable transaction imported from the bank statement.
/// </summary>
public enum PaymentResolutionStatus
{
    /// <summary>The transaction still requires human clarification.</summary>
    Unresolved = 0,

    /// <summary>The transaction was reviewed and has a meaningful classification.</summary>
    Resolved = 1,

    /// <summary>
    /// The transaction was reviewed and intentionally needs no supplier or
    /// financial category, for example a technical transfer that is excluded
    /// from the current cost-classification workflow.
    /// </summary>
    Ignored = 2,
}
