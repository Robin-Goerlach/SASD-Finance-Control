using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Reconciliation;

/// <summary>Derived payment coverage for one incoming invoice.</summary>
public enum InvoicePaymentCoverageStatus
{
    Open = 0,
    PartiallyPaid = 1,
    Paid = 2,
}

/// <summary>Input for creating a project.</summary>
public sealed record CreateProjectRequest(
    string Name,
    string? Description,
    DateOnly? StartDate,
    DateOnly? EndDate);

/// <summary>Input for editing a project.</summary>
public sealed record UpdateProjectRequest(
    Guid Id,
    string Name,
    string? Description,
    DateOnly? StartDate,
    DateOnly? EndDate);

/// <summary>Compact project representation.</summary>
public sealed record ProjectListItem(
    Guid Id,
    string ProjectNumber,
    string Name,
    string? Description,
    DateOnly? StartDate,
    DateOnly? EndDate,
    bool IsActive);

/// <summary>Input for creating a cost centre.</summary>
public sealed record CreateCostCenterRequest(string Code, string Name, string? Description);

/// <summary>Input for editing a cost centre.</summary>
public sealed record UpdateCostCenterRequest(Guid Id, string Name, string? Description);

/// <summary>Compact cost-centre representation.</summary>
public sealed record CostCenterListItem(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    bool IsActive);

/// <summary>One active or voided invoice payment allocation.</summary>
public sealed record InvoicePaymentAllocationItem(
    Guid Id,
    int BankTransactionId,
    DateOnly BookingDate,
    string Counterparty,
    string Description,
    decimal TransactionAmount,
    decimal AllocatedAmount,
    string CurrencyCode,
    string? Note,
    bool IsVoided,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? VoidedAtUtc,
    string? VoidReason);

/// <summary>Derived payment summary for one invoice.</summary>
public sealed record InvoicePaymentSummary(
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
    InvoicePaymentCoverageStatus CoverageStatus,
    IReadOnlyList<InvoicePaymentAllocationItem> Allocations);

/// <summary>Bank-transaction candidate for an invoice payment allocation.</summary>
public sealed record InvoicePaymentCandidate(
    int BankTransactionId,
    DateOnly BookingDate,
    string Counterparty,
    string Description,
    decimal TransactionAmount,
    decimal AlreadyAllocatedAmount,
    decimal AvailableAmount,
    string CurrencyCode);

/// <summary>Input for allocating an immutable bank transaction to an invoice.</summary>
public sealed record AllocateInvoicePaymentRequest(
    Guid InvoiceId,
    int BankTransactionId,
    decimal Amount,
    string? Note);

/// <summary>Input for voiding a previously created invoice payment allocation.</summary>
public sealed record VoidAllocationRequest(Guid AllocationId, string Reason);

/// <summary>One actual bank transaction matched to a contract.</summary>
public sealed record ContractPaymentMatchItem(
    Guid Id,
    int BankTransactionId,
    DateOnly BookingDate,
    decimal Amount,
    string CurrencyCode,
    string Counterparty,
    string Description,
    string? Note,
    bool IsVoided,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? VoidedAtUtc,
    string? VoidReason);

/// <summary>Contract plus actual matched bank transactions.</summary>
public sealed record ContractPaymentSummary(
    Guid ContractId,
    string ContractNumber,
    string SupplierDisplayName,
    string Title,
    ContractStatus Status,
    decimal? ExpectedAmount,
    string CurrencyCode,
    ContractPaymentFrequency PaymentFrequency,
    IReadOnlyList<ContractPaymentMatchItem> Matches);

/// <summary>Input for matching a transaction to a contract.</summary>
public sealed record MatchContractPaymentRequest(Guid ContractId, int BankTransactionId, string? Note);

/// <summary>One net-cost allocation of an invoice line.</summary>
public sealed record InvoiceLineCostAllocationItem(
    Guid Id,
    Guid InvoiceLineId,
    Guid? ProjectId,
    string? ProjectDisplayName,
    Guid? CostCenterId,
    string? CostCenterDisplayName,
    decimal NetAmount,
    string? Note,
    bool IsVoided,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? VoidedAtUtc,
    string? VoidReason);

/// <summary>Invoice line plus derived cost-allocation totals.</summary>
public sealed record InvoiceLineCostSummary(
    Guid InvoiceId,
    string InvoiceNumber,
    Guid InvoiceLineId,
    int Position,
    string Description,
    decimal LineNetAmount,
    decimal AllocatedNetAmount,
    decimal RemainingNetAmount,
    string CurrencyCode,
    IReadOnlyList<InvoiceLineCostAllocationItem> Allocations);

/// <summary>Input for allocating an invoice-line net amount to project/cost centre.</summary>
public sealed record AllocateInvoiceLineCostRequest(
    Guid InvoiceId,
    Guid InvoiceLineId,
    Guid? ProjectId,
    Guid? CostCenterId,
    decimal NetAmount,
    string? Note);
