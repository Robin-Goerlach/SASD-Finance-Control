namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents a hierarchical financial classification category.
/// </summary>
/// <remarks>
/// Categories classify costs and later financial objects. They are explicitly
/// not projects or cost centres; those remain independent concepts so future
/// invoice-line allocations can use them without overloading this hierarchy.
/// </remarks>
public sealed class Category
{
    private Category(Guid id, string name, string? description, Guid? parentId, bool isActive)
    {
        Id = id == Guid.Empty ? throw new ArgumentException("A category id is required.", nameof(id)) : id;
        Name = NormalizeRequired(name, 120, nameof(name));
        Description = NormalizeOptional(description, 1000, nameof(description));
        ParentId = parentId;
        IsActive = isActive;

        if (ParentId == Id)
        {
            throw new ArgumentException("A category cannot be its own parent.", nameof(parentId));
        }
    }

    /// <summary>Gets the stable technical identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets the category name.</summary>
    public string Name { get; private set; }

    /// <summary>Gets an optional explanatory description.</summary>
    public string? Description { get; private set; }

    /// <summary>Gets the parent category identifier, or null for a root node.</summary>
    public Guid? ParentId { get; private set; }

    /// <summary>Gets whether the category is currently available for use.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Creates a new category.</summary>
    public static Category Create(string name, string? description = null, Guid? parentId = null)
        => new(Guid.NewGuid(), name, description, parentId, isActive: true);

    /// <summary>Restores a category from persistence.</summary>
    public static Category Restore(Guid id, string name, string? description, Guid? parentId, bool isActive)
        => new(id, name, description, parentId, isActive);

    /// <summary>Updates category text and hierarchy position.</summary>
    /// <remarks>
    /// Aggregate-local self-parenting is checked here. Cross-record cycle
    /// detection belongs to the application service because it needs repository
    /// access to inspect ancestors.
    /// </remarks>
    public void Update(string name, string? description, Guid? parentId)
    {
        if (parentId == Id)
        {
            throw new ArgumentException("A category cannot be its own parent.", nameof(parentId));
        }

        Name = NormalizeRequired(name, 120, nameof(name));
        Description = NormalizeOptional(description, 1000, nameof(description));
        ParentId = parentId;
    }

    /// <summary>Marks the category inactive without removing historical links.</summary>
    public void Deactivate() => IsActive = false;

    /// <summary>Reactivates a category.</summary>
    public void Activate() => IsActive = true;

    private static string NormalizeRequired(string value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"The value may not exceed {maxLength} characters.", parameterName);
        }

        return normalized;
    }

    private static string? NormalizeOptional(string? value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"The value may not exceed {maxLength} characters.", parameterName);
        }

        return normalized;
    }
}
