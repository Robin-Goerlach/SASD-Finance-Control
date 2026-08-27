using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Reconciliation;

/// <summary>Persistence boundary for project master data.</summary>
public interface IProjectRepository
{
    Task<string> ReserveNextProjectNumberAsync(CancellationToken cancellationToken = default);
    Task AddAsync(FinanceProject project, CancellationToken cancellationToken = default);
    Task UpdateAsync(FinanceProject project, CancellationToken cancellationToken = default);
    Task<FinanceProject?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FinanceProject>> SearchAsync(string? searchText, bool includeInactive, CancellationToken cancellationToken = default);
}
