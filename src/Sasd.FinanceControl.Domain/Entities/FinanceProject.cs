namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents an internal project that can receive cost allocations from invoice lines.
/// </summary>
/// <remarks>
/// Projects are intentionally separate from financial categories and cost centres.
/// A project answers "what initiative/product was this cost for?", while a cost
/// centre answers "which organisational unit carries the cost?".
/// </remarks>
public sealed class FinanceProject
{
    private FinanceProject(
        Guid id,
        string projectNumber,
        string name,
        string? description,
        DateOnly? startDate,
        DateOnly? endDate,
        bool isActive)
    {
        Id = id == Guid.Empty
            ? throw new ArgumentException("A project id is required.", nameof(id))
            : id;
        ProjectNumber = NormalizeRequired(projectNumber, 40, nameof(projectNumber)).ToUpperInvariant();
        Apply(name, description, startDate, endDate);
        IsActive = isActive;
    }

    /// <summary>Gets the technical identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets the stable, human-readable SASD project number.</summary>
    public string ProjectNumber { get; }

    /// <summary>Gets the project name.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Gets an optional project description.</summary>
    public string? Description { get; private set; }

    /// <summary>Gets the optional business start date.</summary>
    public DateOnly? StartDate { get; private set; }

    /// <summary>Gets the optional business end date.</summary>
    public DateOnly? EndDate { get; private set; }

    /// <summary>Gets whether new allocations may use the project.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Creates a new project.</summary>
    public static FinanceProject Create(
        string projectNumber,
        string name,
        string? description,
        DateOnly? startDate,
        DateOnly? endDate)
        => new(Guid.NewGuid(), projectNumber, name, description, startDate, endDate, isActive: true);

    /// <summary>Restores a persisted project.</summary>
    public static FinanceProject Restore(
        Guid id,
        string projectNumber,
        string name,
        string? description,
        DateOnly? startDate,
        DateOnly? endDate,
        bool isActive)
        => new(id, projectNumber, name, description, startDate, endDate, isActive);

    /// <summary>Updates editable project metadata.</summary>
    public void Update(string name, string? description, DateOnly? startDate, DateOnly? endDate)
        => Apply(name, description, startDate, endDate);

    /// <summary>Changes whether the project may be selected for new allocations.</summary>
    public void SetActive(bool isActive) => IsActive = isActive;

    private void Apply(string name, string? description, DateOnly? startDate, DateOnly? endDate)
    {
        if (startDate is DateOnly start && endDate is DateOnly end && end < start)
        {
            throw new ArgumentException("The project end date must not be before its start date.", nameof(endDate));
        }

        Name = NormalizeRequired(name, 200, nameof(name));
        Description = NormalizeOptional(description, 4000, nameof(description));
        StartDate = startDate;
        EndDate = endDate;
    }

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
