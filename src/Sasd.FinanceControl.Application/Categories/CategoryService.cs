using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Categories;

/// <summary>
/// Coordinates hierarchical category maintenance and protects the hierarchy
/// from invalid parent references and cycles.
/// </summary>
public sealed class CategoryService
{
    private readonly ICategoryRepository _repository;

    /// <summary>Initializes the service.</summary>
    public CategoryService(ICategoryRepository repository)
    {
        _repository = repository;
    }

    /// <summary>Creates a category after validating the optional parent.</summary>
    public async Task<CategoryItem> CreateAsync(
        CreateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await EnsureParentExistsAsync(request.ParentId, cancellationToken).ConfigureAwait(false);

        var category = Category.Create(request.Name, request.Description, request.ParentId);
        await _repository.AddAsync(category, cancellationToken).ConfigureAwait(false);
        return await ToItemAsync(category, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Updates a category while preventing hierarchy cycles.</summary>
    public async Task<CategoryItem> UpdateAsync(
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var category = await GetRequiredAsync(request.Id, cancellationToken).ConfigureAwait(false);

        await EnsureParentExistsAsync(request.ParentId, cancellationToken).ConfigureAwait(false);
        await EnsureNoCycleAsync(category.Id, request.ParentId, cancellationToken).ConfigureAwait(false);

        category.Update(request.Name, request.Description, request.ParentId);
        await _repository.UpdateAsync(category, cancellationToken).ConfigureAwait(false);
        return await ToItemAsync(category, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Activates or deactivates a category.</summary>
    public async Task SetActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        var category = await GetRequiredAsync(id, cancellationToken).ConfigureAwait(false);
        if (isActive)
        {
            category.Activate();
        }
        else
        {
            category.Deactivate();
        }

        await _repository.UpdateAsync(category, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Returns categories filtered by a simple name/description search.</summary>
    public async Task<IReadOnlyList<CategoryItem>> SearchAsync(
        string? searchText,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var categories = await _repository.GetAllAsync(includeInactive, cancellationToken).ConfigureAwait(false);
        var byId = categories.ToDictionary(category => category.Id);
        var normalizedSearch = searchText?.Trim();

        return categories
            .Where(category => string.IsNullOrWhiteSpace(normalizedSearch) ||
                category.Name.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ||
                (category.Description?.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ?? false))
            .OrderBy(category => BuildPath(category, byId), StringComparer.CurrentCultureIgnoreCase)
            .Select(category => new CategoryItem(
                category.Id,
                category.Name,
                category.Description,
                category.ParentId,
                category.ParentId is Guid parentId && byId.TryGetValue(parentId, out var parent)
                    ? parent.Name
                    : null,
                category.IsActive))
            .ToArray();
    }

    /// <summary>Returns all categories for parent-selection controls.</summary>
    public async Task<IReadOnlyList<CategoryItem>> GetAllAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
        => await SearchAsync(null, includeInactive, cancellationToken).ConfigureAwait(false);

    private async Task<Category> GetRequiredAsync(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A category id is required.", nameof(id));
        }

        return await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Die ausgewählte Kategorie wurde nicht gefunden.");
    }

    private async Task EnsureParentExistsAsync(Guid? parentId, CancellationToken cancellationToken)
    {
        if (parentId is null)
        {
            return;
        }

        if (parentId == Guid.Empty ||
            await _repository.GetByIdAsync(parentId.Value, cancellationToken).ConfigureAwait(false) is null)
        {
            throw new ArgumentException("Die ausgewählte übergeordnete Kategorie existiert nicht.", nameof(parentId));
        }
    }

    private async Task EnsureNoCycleAsync(
        Guid categoryId,
        Guid? proposedParentId,
        CancellationToken cancellationToken)
    {
        var currentParentId = proposedParentId;
        var visited = new HashSet<Guid>();

        while (currentParentId is Guid id)
        {
            if (id == categoryId)
            {
                throw new ArgumentException(
                    "Die Kategoriehierarchie darf keinen Kreis enthalten.",
                    nameof(proposedParentId));
            }

            // This also detects already-corrupted persistence data and prevents
            // the application from looping forever while traversing ancestors.
            if (!visited.Add(id))
            {
                throw new InvalidOperationException("Die gespeicherte Kategoriehierarchie enthält bereits einen Kreis.");
            }

            var parent = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
                ?? throw new MasterDataNotFoundException("Eine übergeordnete Kategorie wurde nicht gefunden.");

            currentParentId = parent.ParentId;
        }
    }

    private async Task<CategoryItem> ToItemAsync(Category category, CancellationToken cancellationToken)
    {
        string? parentName = null;
        if (category.ParentId is Guid parentId)
        {
            parentName = (await _repository.GetByIdAsync(parentId, cancellationToken).ConfigureAwait(false))?.Name;
        }

        return new CategoryItem(
            category.Id,
            category.Name,
            category.Description,
            category.ParentId,
            parentName,
            category.IsActive);
    }

    private static string BuildPath(Category category, IReadOnlyDictionary<Guid, Category> byId)
    {
        var names = new Stack<string>();
        var current = category;
        var visited = new HashSet<Guid>();

        while (visited.Add(current.Id))
        {
            names.Push(current.Name);
            if (current.ParentId is not Guid parentId || !byId.TryGetValue(parentId, out var parent))
            {
                break;
            }

            current = parent;
        }

        return string.Join(" / ", names);
    }
}
