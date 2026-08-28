using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Assets;

/// <summary>Input for creating an operational asset.</summary>
public sealed record CreateAssetRequest(string Name, AssetStatus Status, string? Manufacturer, string? Model,
    string? SerialNumber, string? InventoryTag, string? Location, string? ResponsibleParty,
    DateOnly? AcquisitionDate, decimal? AcquisitionNetValue, DateOnly? WarrantyEndDate,
    Guid? SourcePurchaseOrderLineId, string? Notes);

/// <summary>Input for editing mutable asset metadata.</summary>
public sealed record UpdateAssetRequest(Guid Id, string Name, AssetStatus Status, string? Manufacturer, string? Model,
    string? SerialNumber, string? InventoryTag, string? Location, string? ResponsibleParty,
    DateOnly? AcquisitionDate, decimal? AcquisitionNetValue, DateOnly? WarrantyEndDate, string? Notes);

public sealed record AssetSearchCriteria(string? SearchText, AssetStatus? Status, bool IncludeRetired);

public sealed record AssetListItem(Guid Id, string AssetNumber, string Name, AssetStatus Status, string? Manufacturer,
    string? Model, string? SerialNumber, string? InventoryTag, string? Location, string? ResponsibleParty,
    DateOnly? AcquisitionDate, decimal? AcquisitionNetValue, DateOnly? WarrantyEndDate, bool HasPurchaseOrderSource);

public sealed record AssetSourceDetails(Guid PurchaseOrderLineId, Guid PurchaseOrderId, string OrderNumber,
    string ItemName, string SupplierNumber, string SupplierName, DateOnly OrderDate, decimal LineNetAmount,
    string CurrencyCode);

public sealed record AssetDetails(Guid Id, string AssetNumber, string Name, AssetStatus Status, string? Manufacturer,
    string? Model, string? SerialNumber, string? InventoryTag, string? Location, string? ResponsibleParty,
    DateOnly? AcquisitionDate, decimal? AcquisitionNetValue, DateOnly? WarrantyEndDate,
    Guid? SourcePurchaseOrderLineId, AssetSourceDetails? Source, string? Notes);

public sealed record AssetSourceCandidate(Guid PurchaseOrderLineId, Guid PurchaseOrderId, string OrderNumber,
    string ItemName, string SupplierNumber, string SupplierName, DateOnly OrderDate, decimal LineNetAmount,
    string CurrencyCode);
