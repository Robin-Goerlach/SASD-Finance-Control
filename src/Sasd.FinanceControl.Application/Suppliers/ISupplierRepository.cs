using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Suppliers;

/// <summary>
/// Persistence abstraction for supplier master data.
/// </summary>
public interface ISupplierRepository
{
    /// <summary>Atomically reserves the next human-readable supplier number.</summary>
    Task<string> ReserveNextSupplierNumberAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds a new supplier.</summary>
    Task AddAsync(Supplier supplier, CancellationToken cancellationToken = default);

    /// <summary>Persists changes to an existing supplier.</summary>
    Task UpdateAsync(Supplier supplier, CancellationToken cancellationToken = default);

    /// <summary>Reads one supplier by technical id.</summary>
    Task<Supplier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Searches suppliers by number/name/type/contact/location.</summary>
    Task<IReadOnlyList<Supplier>> SearchAsync(
        string? searchText,
        bool includeInactive,
        CancellationToken cancellationToken = default);
}
