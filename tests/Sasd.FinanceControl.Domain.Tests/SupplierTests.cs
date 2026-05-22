using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class SupplierTests
{
    [Fact]
    public void Constructor_WithValidValues_CreatesActiveSupplier()
    {
        var supplier = new Supplier("Telekom", "telecommunication");

        Assert.Equal("Telekom", supplier.SupplierName);
        Assert.Equal("telecommunication", supplier.SupplierType);
        Assert.True(supplier.IsActive);
    }

    [Fact]
    public void Deactivate_SetsSupplierInactive()
    {
        var supplier = new Supplier("Telekom", "telecommunication");

        supplier.Deactivate();

        Assert.False(supplier.IsActive);
    }
}
