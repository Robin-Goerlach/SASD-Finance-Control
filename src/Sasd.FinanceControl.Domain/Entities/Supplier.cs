namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents a supplier or business partner used for contracts, orders, invoices and payments.
/// </summary>
public sealed class Supplier
{
    public int Id { get; init; }

    public string SupplierName { get; private set; }

    public string SupplierType { get; private set; }

    public bool IsActive { get; private set; } = true;

    public Supplier(string supplierName, string supplierType)
    {
        if (string.IsNullOrWhiteSpace(supplierName))
        {
            throw new ArgumentException("Supplier name must not be empty.", nameof(supplierName));
        }

        if (string.IsNullOrWhiteSpace(supplierType))
        {
            throw new ArgumentException("Supplier type must not be empty.", nameof(supplierType));
        }

        SupplierName = supplierName.Trim();
        SupplierType = supplierType.Trim();
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}
