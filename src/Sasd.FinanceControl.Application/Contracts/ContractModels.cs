using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Contracts;

/// <summary>Input for creating a contract or subscription.</summary>
public sealed record CreateContractRequest(
    Guid SupplierId,
    string Title,
    string ContractType,
    string? ExternalContractNumber,
    ContractStatus Status,
    DateOnly StartDate,
    DateOnly? EndDate,
    DateOnly? NextCancellationDeadline,
    int? NoticePeriodDays,
    bool AutoRenewal,
    int? RenewalPeriodMonths,
    decimal? ExpectedAmount,
    string CurrencyCode,
    ContractPaymentFrequency PaymentFrequency,
    DateOnly? FirstExpectedPaymentDate,
    string? Notes);

/// <summary>Input for updating an existing contract.</summary>
public sealed record UpdateContractRequest(
    Guid Id,
    Guid SupplierId,
    string Title,
    string ContractType,
    string? ExternalContractNumber,
    ContractStatus Status,
    DateOnly StartDate,
    DateOnly? EndDate,
    DateOnly? NextCancellationDeadline,
    int? NoticePeriodDays,
    bool AutoRenewal,
    int? RenewalPeriodMonths,
    decimal? ExpectedAmount,
    string CurrencyCode,
    ContractPaymentFrequency PaymentFrequency,
    DateOnly? FirstExpectedPaymentDate,
    string? Notes);

/// <summary>Optional filters used by contract list views.</summary>
public sealed record ContractSearchCriteria(
    string? SearchText,
    Guid? SupplierId,
    ContractStatus? Status,
    bool IncludeEnded);

/// <summary>Compact contract representation for list presentation.</summary>
public sealed record ContractListItem(
    Guid Id,
    string ContractNumber,
    Guid SupplierId,
    string SupplierNumber,
    string SupplierName,
    string Title,
    string ContractType,
    string? ExternalContractNumber,
    ContractStatus Status,
    DateOnly StartDate,
    DateOnly? EndDate,
    DateOnly? NextCancellationDeadline,
    decimal? ExpectedAmount,
    string CurrencyCode,
    ContractPaymentFrequency PaymentFrequency);

/// <summary>Archived document linked to a contract.</summary>
public sealed record ContractDocumentItem(
    Guid DocumentId,
    DocumentType DocumentType,
    string OriginalFileName,
    DateOnly? DocumentDate,
    string Sha256Hash);

/// <summary>Complete contract details used by editor dialogs.</summary>
public sealed record ContractDetails(
    Guid Id,
    string ContractNumber,
    Guid SupplierId,
    string SupplierNumber,
    string SupplierName,
    string Title,
    string ContractType,
    string? ExternalContractNumber,
    ContractStatus Status,
    DateOnly StartDate,
    DateOnly? EndDate,
    DateOnly? NextCancellationDeadline,
    int? NoticePeriodDays,
    bool AutoRenewal,
    int? RenewalPeriodMonths,
    decimal? ExpectedAmount,
    string CurrencyCode,
    ContractPaymentFrequency PaymentFrequency,
    DateOnly? FirstExpectedPaymentDate,
    string? Notes,
    IReadOnlyList<ContractDocumentItem> Documents);

/// <summary>One calculated expected payment occurrence.</summary>
public sealed record ContractPaymentProjectionItem(
    DateOnly DueDate,
    decimal Amount,
    string CurrencyCode,
    int SequenceNumber);
