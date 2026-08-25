using Xunit;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class SupplierTests
{
    [Fact]
    public void Constructor_WithValidValues_NormalizesAndActivatesSupplier()
    {
        // Arrange / Act
        var supplier = new Supplier("  Example Hosting GmbH  ", "  Hosting  ");

        // Assert
        Assert.Equal("Example Hosting GmbH", supplier.SupplierName);
        Assert.Equal("Hosting", supplier.SupplierType);
        Assert.True(supplier.IsActive);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithoutName_ThrowsArgumentException(string invalidName)
    {
        // Act
        var action = () => new Supplier(invalidName, "Hosting");

        // Assert
        var exception = Assert.Throws<ArgumentException>(action);
        Assert.Equal("supplierName", exception.ParamName);
    }

    [Fact]
    public void Deactivate_ActiveSupplier_MarksSupplierInactive()
    {
        // Arrange
        var supplier = new Supplier("Example Hosting GmbH", "Hosting");

        // Act
        supplier.Deactivate();

        // Assert
        Assert.False(supplier.IsActive);
    }
}
