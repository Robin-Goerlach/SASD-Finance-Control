using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class SupplierTests
{
    [Fact]
    public void Create_WithValidValues_NormalizesAndActivatesSupplier()
    {
        var supplier = Supplier.Create(
            " SUP-000001 ",
            "  Example Hosting GmbH  ",
            "  Hosting  ",
            email: "info@example.test",
            countryCode: " de ",
            paymentTermsDays: 14);

        Assert.NotEqual(Guid.Empty, supplier.Id);
        Assert.Equal("SUP-000001", supplier.SupplierNumber);
        Assert.Equal("Example Hosting GmbH", supplier.SupplierName);
        Assert.Equal("Hosting", supplier.SupplierType);
        Assert.Equal("DE", supplier.CountryCode);
        Assert.Equal(14, supplier.PaymentTermsDays);
        Assert.True(supplier.IsActive);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutName_ThrowsArgumentException(string invalidName)
    {
        var action = () => Supplier.Create("SUP-000001", invalidName, "Hosting");

        var exception = Assert.Throws<ArgumentException>(action);
        Assert.Equal("supplierName", exception.ParamName);
    }

    [Fact]
    public void Create_WithInvalidEmail_ThrowsArgumentException()
    {
        var action = () => Supplier.Create(
            "SUP-000001",
            "Example Hosting GmbH",
            "Hosting",
            email: "not-an-email");

        var exception = Assert.Throws<ArgumentException>(action);
        Assert.Equal("email", exception.ParamName);
    }

    [Fact]
    public void DeactivateAndActivate_PreserveEntityAndToggleStatus()
    {
        var supplier = Supplier.Create("SUP-000001", "Example Hosting GmbH", "Hosting");

        supplier.Deactivate();
        Assert.False(supplier.IsActive);

        supplier.Activate();
        Assert.True(supplier.IsActive);
    }
}
