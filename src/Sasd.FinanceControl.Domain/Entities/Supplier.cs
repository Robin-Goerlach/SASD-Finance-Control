namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents a supplier or service provider with whom SASD has a business
/// relationship.
/// </summary>
/// <remarks>
/// Milestone 1 intentionally keeps the supplier aggregate small. Addresses,
/// contacts, contracts, payment terms and further master data belong to later
/// milestones. The entity already protects its basic invariants so those later
/// features can build on a trustworthy domain object.
/// </remarks>
public sealed class Supplier
{
    /// <summary>
    /// Gets the persistence identifier.
    /// </summary>
    /// <remarks>
    /// The value is assigned by the persistence layer in a later milestone.
    /// Domain behavior must not depend on a particular database technology.
    /// </remarks>
    public int Id { get; init; }

    /// <summary>
    /// Gets the supplier's display name.
    /// </summary>
    public string SupplierName { get; private set; }

    /// <summary>
    /// Gets the supplier type, for example hosting provider or landlord.
    /// </summary>
    public string SupplierType { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the supplier is currently active.
    /// </summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>
    /// Initializes a new supplier.
    /// </summary>
    /// <param name="supplierName">Human-readable supplier name.</param>
    /// <param name="supplierType">Business classification of the supplier.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="supplierName"/> or
    /// <paramref name="supplierType"/> is empty or whitespace.
    /// </exception>
    public Supplier(string supplierName, string supplierType)
    {
        if (string.IsNullOrWhiteSpace(supplierName))
        {
            throw new ArgumentException("A supplier name is required.", nameof(supplierName));
        }

        if (string.IsNullOrWhiteSpace(supplierType))
        {
            throw new ArgumentException("A supplier type is required.", nameof(supplierType));
        }

        SupplierName = supplierName.Trim();
        SupplierType = supplierType.Trim();
    }

    /// <summary>
    /// Marks the supplier as inactive without deleting historical information.
    /// </summary>
    /// <remarks>
    /// Financial software should preserve traceability. Deactivation is
    /// therefore preferred over deleting a supplier that may already be linked
    /// to contracts, invoices or bank transactions.
    /// </remarks>
    public void Deactivate()
    {
        IsActive = false;
    }
}
