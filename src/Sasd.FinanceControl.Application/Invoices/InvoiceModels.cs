using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Invoices;

/// <summary>Editable input for one invoice line.</summary>
public sealed record InvoiceLineRequest(
    Guid? Id,
    string Description,
    decimal Quantity,
    string? Unit,
    decimal UnitPriceNet,
    decimal TaxRatePercent);

/// <summary>Input for creating an incoming supplier invoice.</summary>
public sealed record CreateInvoiceRequest(
    Guid SupplierId,
    string? ExternalInvoiceNumber,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    DateOnly? ServicePeriodFrom,
    DateOnly? ServicePeriodTo,
    InvoiceStatus Status,
    string CurrencyCode,
    string? Notes,
    IReadOnlyList<InvoiceLineRequest> Lines);

/// <summary>Input for updating an existing incoming supplier invoice.</summary>
public sealed record UpdateInvoiceRequest(
    Guid Id,
    Guid SupplierId,
    string? ExternalInvoiceNumber,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    DateOnly? ServicePeriodFrom,
    DateOnly? ServicePeriodTo,
    InvoiceStatus Status,
    string CurrencyCode,
    string? Notes,
    IReadOnlyList<InvoiceLineRequest> Lines);

/// <summary>Optional filters for invoice list views.</summary>
public sealed record InvoiceSearchCriteria(
    string? SearchText,
    Guid? SupplierId,
    InvoiceStatus? Status,
    bool IncludeCancelled);

/// <summary>Compact invoice row for list presentation.</summary>
public sealed record InvoiceListItem(
    Guid Id,
    string InvoiceNumber,
    Guid SupplierId,
    string SupplierNumber,
    string SupplierName,
    string? ExternalInvoiceNumber,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    InvoiceStatus Status,
    string CurrencyCode,
    decimal NetAmount,
    decimal TaxAmount,
    decimal GrossAmount,
    int LineCount);

/// <summary>One line item returned for invoice editing and presentation.</summary>
public sealed record InvoiceLineDetails(
    Guid Id,
    int Position,
    string Description,
    decimal Quantity,
    string? Unit,
    decimal UnitPriceNet,
    decimal TaxRatePercent,
    decimal NetAmount,
    decimal TaxAmount,
    decimal GrossAmount);

/// <summary>Archived document linked to an invoice.</summary>
public sealed record InvoiceDocumentItem(
    Guid DocumentId,
    DocumentType DocumentType,
    string OriginalFileName,
    DateOnly? DocumentDate,
    string Sha256Hash);

/// <summary>Complete invoice details used by the editor.</summary>
public sealed record InvoiceDetails(
    Guid Id,
    string InvoiceNumber,
    Guid SupplierId,
    string SupplierNumber,
    string SupplierName,
    string? ExternalInvoiceNumber,
    DateOnly InvoiceDate,
    DateOnly? DueDate,
    DateOnly? ServicePeriodFrom,
    DateOnly? ServicePeriodTo,
    InvoiceStatus Status,
    string CurrencyCode,
    string? Notes,
    decimal NetAmount,
    decimal TaxAmount,
    decimal GrossAmount,
    IReadOnlyList<InvoiceLineDetails> Lines,
    IReadOnlyList<InvoiceDocumentItem> Documents);
