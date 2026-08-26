namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Describes the business lifecycle of an incoming supplier invoice.
/// </summary>
/// <remarks>
/// Payment state is deliberately not encoded here. From Milestone 8 onward it
/// will be derived from links to immutable bank transactions. This prevents a
/// manually selected "paid" flag from contradicting the bank statement.
/// </remarks>
public enum InvoiceStatus
{
    /// <summary>The invoice is being captured and may still be incomplete.</summary>
    Draft = 1,

    /// <summary>The invoice has been checked sufficiently to become an open liability.</summary>
    Open = 2,

    /// <summary>The invoice is being disputed or clarified with the supplier.</summary>
    Disputed = 3,

    /// <summary>The invoice was cancelled/stornoed and must not be treated as an open liability.</summary>
    Cancelled = 4,
}
