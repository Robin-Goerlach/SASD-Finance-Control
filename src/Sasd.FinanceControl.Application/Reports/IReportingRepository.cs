namespace Sasd.FinanceControl.Application.Reports;

/// <summary>
/// Read-only persistence boundary for Milestone 10 reports.
/// </summary>
/// <remarks>
/// Reporting queries never update financial source data. Implementations must
/// also preserve exact decimal semantics; monetary text columns in SQLite must
/// not be aggregated through floating-point SQL conversions.
/// </remarks>
public interface IReportingRepository
{
    /// <summary>Gets exact cash-flow totals grouped by currency.</summary>
    Task<IReadOnlyList<CashFlowSummary>> GetCashFlowAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default);

    /// <summary>Gets actual bank-debit costs grouped by assigned supplier.</summary>
    Task<IReadOnlyList<CostBreakdownRow>> GetSupplierCostsAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default);

    /// <summary>Gets actual bank-debit costs grouped by assigned finance category.</summary>
    Task<IReadOnlyList<CostBreakdownRow>> GetCategoryCostsAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default);

    /// <summary>Gets allocated invoice-line net costs grouped by project.</summary>
    Task<IReadOnlyList<CostBreakdownRow>> GetProjectCostsAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default);

    /// <summary>Gets allocated invoice-line net costs grouped by cost centre.</summary>
    Task<IReadOnlyList<CostBreakdownRow>> GetCostCenterCostsAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default);

    /// <summary>Gets invoices still financially open at the supplied cutoff date.</summary>
    Task<IReadOnlyList<OpenInvoiceReportRow>> GetOpenInvoicesAsync(
        DateOnly asOf,
        CancellationToken cancellationToken = default);

    /// <summary>Gets bank transactions not yet clarified during the period.</summary>
    Task<IReadOnlyList<UnresolvedBankTransactionReportRow>> GetUnresolvedTransactionsAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default);

    /// <summary>Gets cancellation deadlines inside the reporting period.</summary>
    Task<IReadOnlyList<ContractDeadlineReportRow>> GetContractDeadlinesAsync(
        ReportingPeriod period,
        CancellationToken cancellationToken = default);

    /// <summary>Gets recurring contract obligations active at the cutoff date.</summary>
    Task<IReadOnlyList<FixedCostReportRow>> GetFixedCostsAsync(
        DateOnly asOf,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets remaining invoice-line net cost not yet assigned to a project or
    /// cost centre at the cutoff date.
    /// </summary>
    Task<IReadOnlyList<UnallocatedInvoiceCostSummary>> GetUnallocatedInvoiceCostsAsync(
        DateOnly asOf,
        CancellationToken cancellationToken = default);
}
