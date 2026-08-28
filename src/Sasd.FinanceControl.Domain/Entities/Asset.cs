namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>Represents one durable asset or operating resource managed by SASD Finance Control.</summary>
/// <remarks>
/// The asset register is operational rather than tax-accounting functionality. Acquisition value is
/// retained as factual procurement metadata; depreciation and book values are deliberately not derived here.
/// An optional purchase-order-line origin is immutable after creation so provenance cannot silently drift.
/// </remarks>
public sealed class Asset
{
    private Asset(Guid id, string assetNumber, string name, AssetStatus status, string? manufacturer,
        string? model, string? serialNumber, string? inventoryTag, string? location, string? responsibleParty,
        DateOnly? acquisitionDate, decimal? acquisitionNetValue, DateOnly? warrantyEndDate,
        Guid? sourcePurchaseOrderLineId, string? notes)
    {
        Id = id == Guid.Empty ? throw new ArgumentException("An asset id is required.", nameof(id)) : id;
        AssetNumber = NormalizeRequired(assetNumber, 32, nameof(assetNumber));
        SourcePurchaseOrderLineId = sourcePurchaseOrderLineId;
        Apply(name, status, manufacturer, model, serialNumber, inventoryTag, location, responsibleParty,
            acquisitionDate, acquisitionNetValue, warrantyEndDate, notes);
    }

    public Guid Id { get; }
    public string AssetNumber { get; }
    public string Name { get; private set; } = string.Empty;
    public AssetStatus Status { get; private set; }
    public string? Manufacturer { get; private set; }
    public string? Model { get; private set; }
    public string? SerialNumber { get; private set; }
    public string? InventoryTag { get; private set; }
    public string? Location { get; private set; }
    public string? ResponsibleParty { get; private set; }
    public DateOnly? AcquisitionDate { get; private set; }
    public decimal? AcquisitionNetValue { get; private set; }
    public DateOnly? WarrantyEndDate { get; private set; }
    public Guid? SourcePurchaseOrderLineId { get; }
    public string? Notes { get; private set; }

    public static Asset Create(string assetNumber, string name, AssetStatus status, string? manufacturer,
        string? model, string? serialNumber, string? inventoryTag, string? location, string? responsibleParty,
        DateOnly? acquisitionDate, decimal? acquisitionNetValue, DateOnly? warrantyEndDate,
        Guid? sourcePurchaseOrderLineId, string? notes)
        => new(Guid.NewGuid(), assetNumber, name, status, manufacturer, model, serialNumber, inventoryTag,
            location, responsibleParty, acquisitionDate, acquisitionNetValue, warrantyEndDate,
            sourcePurchaseOrderLineId, notes);

    public static Asset Restore(Guid id, string assetNumber, string name, AssetStatus status, string? manufacturer,
        string? model, string? serialNumber, string? inventoryTag, string? location, string? responsibleParty,
        DateOnly? acquisitionDate, decimal? acquisitionNetValue, DateOnly? warrantyEndDate,
        Guid? sourcePurchaseOrderLineId, string? notes)
        => new(id, assetNumber, name, status, manufacturer, model, serialNumber, inventoryTag, location,
            responsibleParty, acquisitionDate, acquisitionNetValue, warrantyEndDate, sourcePurchaseOrderLineId, notes);

    /// <summary>Updates mutable operational metadata while keeping technical identity and provenance stable.</summary>
    public void Update(string name, AssetStatus status, string? manufacturer, string? model, string? serialNumber,
        string? inventoryTag, string? location, string? responsibleParty, DateOnly? acquisitionDate,
        decimal? acquisitionNetValue, DateOnly? warrantyEndDate, string? notes)
        => Apply(name, status, manufacturer, model, serialNumber, inventoryTag, location, responsibleParty,
            acquisitionDate, acquisitionNetValue, warrantyEndDate, notes);

    private void Apply(string name, AssetStatus status, string? manufacturer, string? model, string? serialNumber,
        string? inventoryTag, string? location, string? responsibleParty, DateOnly? acquisitionDate,
        decimal? acquisitionNetValue, DateOnly? warrantyEndDate, string? notes)
    {
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown asset status.");
        if (acquisitionNetValue is < 0m or > 1_000_000_000m)
            throw new ArgumentOutOfRangeException(nameof(acquisitionNetValue), "The acquisition value is outside the supported range.");
        if (warrantyEndDate is DateOnly warranty && acquisitionDate is DateOnly acquisition && warranty < acquisition)
            throw new ArgumentException("The warranty end date must not precede the acquisition date.", nameof(warrantyEndDate));

        Name = NormalizeRequired(name, 300, nameof(name));
        Status = status;
        Manufacturer = NormalizeOptional(manufacturer, 200, nameof(manufacturer));
        Model = NormalizeOptional(model, 200, nameof(model));
        SerialNumber = NormalizeOptional(serialNumber, 200, nameof(serialNumber));
        InventoryTag = NormalizeOptional(inventoryTag, 120, nameof(inventoryTag));
        Location = NormalizeOptional(location, 300, nameof(location));
        ResponsibleParty = NormalizeOptional(responsibleParty, 300, nameof(responsibleParty));
        AcquisitionDate = acquisitionDate;
        AcquisitionNetValue = acquisitionNetValue;
        WarrantyEndDate = warrantyEndDate;
        Notes = NormalizeOptional(notes, 6000, nameof(notes));
    }

    private static string NormalizeRequired(string value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("A value is required.", parameterName);
        var normalized = value.Trim();
        if (normalized.Length > maxLength) throw new ArgumentException($"The value may not exceed {maxLength} characters.", parameterName);
        return normalized;
    }

    private static string? NormalizeOptional(string? value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = value.Trim();
        if (normalized.Length > maxLength) throw new ArgumentException($"The value may not exceed {maxLength} characters.", parameterName);
        return normalized;
    }
}
