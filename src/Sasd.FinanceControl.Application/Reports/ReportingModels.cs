using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Reports;

/// <summary>
/// Inclusive reporting period used by the Milestone 10 read model.
/// </summary>
public sealed record ReportingPeriod(DateOnly From, DateOnly To);

/// <summary>
/// Exact cash-flow totals for one currency. Different currencies are never
/// added together by the reporting layer.
/// </summary>
public sealed record CashFlowSummary(
    string CurrencyCode,
    int TransactionCount,
    decimal Inflow,
    decimal Outflow,
    decimal NetAmount);

/// <summary>
/// Generic cost row used for supplier, category, project and cost-centre
/// breakdowns.
/// </summary>
/// <remarks>
/// The meaning of <see cref="Amount"/> depends on the dimension. Supplier and
/// category rows represent actual bank debits. Project and cost-centre rows
/// represent allocated invoice-line net costs. The UI labels those bases
/// explicitly so accrual-like cost allocation is not confused with cash flow.
/// </remarks>
public sealed record CostBreakdownRow(
    string DimensionKey,
    string DisplayName,
    string CurrencyCode,
    decimal Amount,
    int SourceCount);

/// <summary>
/// Incoming invoice that still has an outstanding amount as of the report
/// cutoff date.
/// </summary>
public sealed record OpenInvoiceReportRow(
    Guid InvoiceId,
    string InvoiceNumber,
    string SupplierDisplayName,
    string? ExternalInvoiceNumber,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    InvoiceStatus InvoiceStatus,
    string CurrencyCode,
    decimal GrossAmount,
    decimal PaidAmount,
    decimal OutstandingAmount,
    bool IsOverdue);

/// <summary>
/// Immutable bank transaction that still requires business clarification.
/// </summary>
public sealed record UnresolvedBankTransactionReportRow(
    int BankTransactionId,
    DateOnly BookingDate,
    string BankAccountDisplayName,
    string CurrencyCode,
    decimal Amount,
    string Direction,
    string? CounterpartyName,
    string RawDescription);

/// <summary>
/// Contract cancellation deadline occurring inside the selected reporting
/// period.
/// </summary>
public sealed record ContractDeadlineReportRow(
    Guid ContractId,
    string ContractNumber,
    string SupplierDisplayName,
    string Title,
    DateOnly Deadline,
    int DaysFromPeriodStart,
    ContractStatus Status);

/// <summary>
/// One recurring contractual obligation normalized to a monthly and annual
/// comparison amount.
/// </summary>
public sealed record FixedCostReportRow(
    Guid ContractId,
    string ContractNumber,
    string SupplierDisplayName,
    string Title,
    ContractPaymentFrequency PaymentFrequency,
    string CurrencyCode,
    decimal ExpectedPaymentAmount,
    decimal MonthlyEquivalent,
    decimal AnnualEquivalent);

/// <summary>
/// Summarizes invoice-line net cost that has not yet been allocated to a
/// project or cost centre.
/// </summary>
public sealed record UnallocatedInvoiceCostSummary(
    string CurrencyCode,
    int InvoiceLineCount,
    decimal RemainingNetAmount);

/// <summary>Severity of one operational monthly-control check.</summary>
public enum MonthlyControlCheckStatus
{
    /// <summary>The check currently needs no action.</summary>
    Ok = 0,

    /// <summary>The check found items that should be reviewed.</summary>
    Attention = 1,

    /// <summary>The check is informational and does not indicate an error.</summary>
    Information = 2,
}

/// <summary>One human-readable control result for the selected month.</summary>
public sealed record MonthlyControlCheck(
    string Name,
    MonthlyControlCheckStatus Status,
    string Details);

/// <summary>
/// Financial control totals for one currency at the selected month end.
/// </summary>
public sealed record MonthlyControlCurrencySummary(
    string CurrencyCode,
    decimal Inflow,
    decimal Outflow,
    decimal NetCashFlow,
    int OpenInvoiceCount,
    int OverdueInvoiceCount,
    decimal OutstandingInvoiceAmount,
    int UnresolvedTransactionCount,
    decimal UnresolvedTransactionAmount,
    int UnallocatedInvoiceLineCount,
    decimal UnallocatedNetAmount,
    decimal MonthlyFixedCostEquivalent);

/// <summary>
/// Derived monthly-control result. This is an operational review aid, not an
/// accounting period lock and not a substitute for bookkeeping.
/// </summary>
public sealed record MonthlyControlSummary(
    IReadOnlyList<MonthlyControlCheck> Checks,
    IReadOnlyList<MonthlyControlCurrencySummary> CurrencySummaries)
{
    /// <summary>Gets whether at least one check currently requires review.</summary>
    public bool RequiresAttention => Checks.Any(check => check.Status == MonthlyControlCheckStatus.Attention);
}

/// <summary>
/// Complete Milestone 10 reporting snapshot for one selected calendar month.
/// </summary>
public sealed record ReportingSnapshot(
    ReportingPeriod Period,
    IReadOnlyList<CashFlowSummary> CashFlow,
    IReadOnlyList<OpenInvoiceReportRow> OpenInvoices,
    IReadOnlyList<UnresolvedBankTransactionReportRow> UnresolvedTransactions,
    IReadOnlyList<FixedCostReportRow> FixedCosts,
    IReadOnlyList<ContractDeadlineReportRow> ContractDeadlines,
    IReadOnlyList<CostBreakdownRow> SupplierCosts,
    IReadOnlyList<CostBreakdownRow> CategoryCosts,
    IReadOnlyList<CostBreakdownRow> ProjectCosts,
    IReadOnlyList<CostBreakdownRow> CostCenterCosts,
    IReadOnlyList<UnallocatedInvoiceCostSummary> UnallocatedInvoiceCosts,
    MonthlyControlSummary MonthlyControl);
