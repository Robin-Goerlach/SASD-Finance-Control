using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Categories;

/// <summary>Persistence abstraction for financial categories.</summary>
public interface ICategoryRepository
{
    /// <summary>Adds a category.</summary>
    Task AddAsync(Category category, CancellationToken cancellationToken = default);

    /// <summary>Persists an existing category.</summary>
    Task UpdateAsync(Category category, CancellationToken cancellationToken = default);

    /// <summary>Reads a category by id.</summary>
    Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Reads categories, optionally including inactive records.</summary>
    Task<IReadOnlyList<Category>> GetAllAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default);
}
