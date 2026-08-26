namespace Sasd.FinanceControl.Application.Categories;

/// <summary>Input for creating a financial category.</summary>
public sealed record CreateCategoryRequest(string Name, string? Description, Guid? ParentId);

/// <summary>Input for editing a financial category.</summary>
public sealed record UpdateCategoryRequest(Guid Id, string Name, string? Description, Guid? ParentId);

/// <summary>Category representation used by list/editor UI.</summary>
public sealed record CategoryItem(
    Guid Id,
    string Name,
    string? Description,
    Guid? ParentId,
    string? ParentName,
    bool IsActive);
