using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Assets;

/// <summary>Persistence boundary for the operational asset register.</summary>
public interface IAssetRepository
{
    Task<string> ReserveNextAssetNumberAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Asset asset, CancellationToken cancellationToken = default);
    Task UpdateAsync(Asset asset, CancellationToken cancellationToken = default);
    Task<Asset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Asset>> SearchAsync(AssetSearchCriteria criteria, CancellationToken cancellationToken = default);
    Task<AssetSourceDetails?> GetSourceDetailsAsync(Guid purchaseOrderLineId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssetSourceCandidate>> SearchSourceCandidatesAsync(string? searchText, CancellationToken cancellationToken = default);
}
