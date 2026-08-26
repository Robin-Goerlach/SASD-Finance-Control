namespace Sasd.FinanceControl.Application.Suppliers;

/// <summary>Input used when creating supplier master data.</summary>
public sealed record CreateSupplierRequest(
    string SupplierName,
    string SupplierType,
    string? ContactPerson,
    string? Email,
    string? Phone,
    string? Website,
    string? Street,
    string? PostalCode,
    string? City,
    string? CountryCode,
    string? TaxId,
    string? CustomerNumber,
    int? PaymentTermsDays,
    string? Notes);

/// <summary>Input used when editing supplier master data.</summary>
public sealed record UpdateSupplierRequest(
    Guid Id,
    string SupplierName,
    string SupplierType,
    string? ContactPerson,
    string? Email,
    string? Phone,
    string? Website,
    string? Street,
    string? PostalCode,
    string? City,
    string? CountryCode,
    string? TaxId,
    string? CustomerNumber,
    int? PaymentTermsDays,
    string? Notes);

/// <summary>Compact supplier representation used by search/list views.</summary>
public sealed record SupplierListItem(
    Guid Id,
    string SupplierNumber,
    string SupplierName,
    string SupplierType,
    string? City,
    string? Email,
    bool IsActive);

/// <summary>Complete supplier representation used by editor views.</summary>
public sealed record SupplierDetails(
    Guid Id,
    string SupplierNumber,
    string SupplierName,
    string SupplierType,
    string? ContactPerson,
    string? Email,
    string? Phone,
    string? Website,
    string? Street,
    string? PostalCode,
    string? City,
    string? CountryCode,
    string? TaxId,
    string? CustomerNumber,
    int? PaymentTermsDays,
    string? Notes,
    bool IsActive);
