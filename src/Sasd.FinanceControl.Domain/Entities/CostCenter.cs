namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents an organisational cost centre used for invoice-line allocations.
/// </summary>
public sealed class CostCenter
{
    private CostCenter(Guid id, string code, string name, string? description, bool isActive)
    {
        Id = id == Guid.Empty
            ? throw new ArgumentException("A cost-centre id is required.", nameof(id))
            : id;
        Code = NormalizeRequired(code, 40, nameof(code)).ToUpperInvariant();
        Apply(name, description);
        IsActive = isActive;
    }

    /// <summary>Gets the technical identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets the stable business code.</summary>
    public string Code { get; }

    /// <summary>Gets the display name.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Gets optional explanatory text.</summary>
    public string? Description { get; private set; }

    /// <summary>Gets whether the cost centre may be selected for new allocations.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Creates a new cost centre.</summary>
    public static CostCenter Create(string code, string name, string? description)
        => new(Guid.NewGuid(), code, name, description, isActive: true);

    /// <summary>Restores a persisted cost centre.</summary>
    public static CostCenter Restore(Guid id, string code, string name, string? description, bool isActive)
        => new(id, code, name, description, isActive);

    /// <summary>Updates editable metadata.</summary>
    public void Update(string name, string? description) => Apply(name, description);

    /// <summary>Changes the active state without deleting history.</summary>
    public void SetActive(bool isActive) => IsActive = isActive;

    private void Apply(string name, string? description)
    {
        Name = NormalizeRequired(name, 200, nameof(name));
        Description = NormalizeOptional(description, 4000, nameof(description));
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
