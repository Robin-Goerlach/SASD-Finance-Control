using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Reconciliation;

/// <summary>Persistence boundary for cost-centre master data.</summary>
public interface ICostCenterRepository
{
    Task AddAsync(CostCenter costCenter, CancellationToken cancellationToken = default);
    Task UpdateAsync(CostCenter costCenter, CancellationToken cancellationToken = default);
    Task<CostCenter?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CostCenter>> SearchAsync(string? searchText, bool includeInactive, CancellationToken cancellationToken = default);
    Task<bool> CodeExistsAsync(string code, Guid? excludingId, CancellationToken cancellationToken = default);
}
