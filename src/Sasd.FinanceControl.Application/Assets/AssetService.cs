using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Assets;

/// <summary>Coordinates asset-register use cases independently from WinForms and SQLite.</summary>
public sealed class AssetService
{
    private readonly IAssetRepository _repository;

    public AssetService(IAssetRepository repository) => _repository = repository;

    /// <summary>Creates an asset and assigns the next stable SASD asset number.</summary>
    public async Task<AssetDetails> CreateAsync(CreateAssetRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.SourcePurchaseOrderLineId is Guid sourceId)
            _ = await RequireSourceAsync(sourceId, cancellationToken).ConfigureAwait(false);

        var number = await _repository.ReserveNextAssetNumberAsync(cancellationToken).ConfigureAwait(false);
        var asset = Asset.Create(number, request.Name, request.Status, request.Manufacturer, request.Model,
            request.SerialNumber, request.InventoryTag, request.Location, request.ResponsibleParty,
            request.AcquisitionDate, request.AcquisitionNetValue, request.WarrantyEndDate,
            request.SourcePurchaseOrderLineId, request.Notes);
        await _repository.AddAsync(asset, cancellationToken).ConfigureAwait(false);
        return await ToDetailsAsync(asset, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Updates operational metadata without changing the asset identity or procurement origin.</summary>
    public async Task<AssetDetails> UpdateAsync(UpdateAssetRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var asset = await GetRequiredAsync(request.Id, cancellationToken).ConfigureAwait(false);
        asset.Update(request.Name, request.Status, request.Manufacturer, request.Model, request.SerialNumber,
            request.InventoryTag, request.Location, request.ResponsibleParty, request.AcquisitionDate,
            request.AcquisitionNetValue, request.WarrantyEndDate, request.Notes);
        await _repository.UpdateAsync(asset, cancellationToken).ConfigureAwait(false);
        return await ToDetailsAsync(asset, cancellationToken).ConfigureAwait(false);
    }

    public async Task<AssetDetails> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => await ToDetailsAsync(await GetRequiredAsync(id, cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<AssetListItem>> SearchAsync(AssetSearchCriteria criteria, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        var assets = await _repository.SearchAsync(criteria, cancellationToken).ConfigureAwait(false);
        return assets.Select(a => new AssetListItem(a.Id, a.AssetNumber, a.Name, a.Status, a.Manufacturer, a.Model,
            a.SerialNumber, a.InventoryTag, a.Location, a.ResponsibleParty, a.AcquisitionDate,
            a.AcquisitionNetValue, a.WarrantyEndDate, a.SourcePurchaseOrderLineId.HasValue)).ToArray();
    }

    public Task<IReadOnlyList<AssetSourceCandidate>> SearchSourceCandidatesAsync(string? searchText, CancellationToken cancellationToken = default)
        => _repository.SearchSourceCandidatesAsync(searchText, cancellationToken);

    private async Task<Asset> GetRequiredAsync(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty) throw new ArgumentException("An asset id is required.", nameof(id));
        return await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Das ausgewählte Asset wurde nicht gefunden.");
    }

    private async Task<AssetSourceDetails> RequireSourceAsync(Guid sourceId, CancellationToken cancellationToken)
        => await _repository.GetSourceDetailsAsync(sourceId, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Die ausgewählte Bestellposition ist kein verfügbarer Asset-Kandidat.");

    private async Task<AssetDetails> ToDetailsAsync(Asset asset, CancellationToken cancellationToken)
    {
        AssetSourceDetails? source = null;
        if (asset.SourcePurchaseOrderLineId is Guid sourceId)
            source = await _repository.GetSourceDetailsAsync(sourceId, cancellationToken).ConfigureAwait(false);
        return new AssetDetails(asset.Id, asset.AssetNumber, asset.Name, asset.Status, asset.Manufacturer, asset.Model,
            asset.SerialNumber, asset.InventoryTag, asset.Location, asset.ResponsibleParty, asset.AcquisitionDate,
            asset.AcquisitionNetValue, asset.WarrantyEndDate, asset.SourcePurchaseOrderLineId, source, asset.Notes);
    }
}
