using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class CategoryTests
{
    [Fact]
    public void Create_WithoutParent_CreatesActiveRootCategory()
    {
        var category = Category.Create("  Hosting  ", "  Laufende Hostingkosten  ");

        Assert.NotEqual(Guid.Empty, category.Id);
        Assert.Equal("Hosting", category.Name);
        Assert.Equal("Laufende Hostingkosten", category.Description);
        Assert.Null(category.ParentId);
        Assert.True(category.IsActive);
    }

    [Fact]
    public void Update_WithOwnIdAsParent_ThrowsArgumentException()
    {
        var category = Category.Create("Hosting");

        var action = () => category.Update("Hosting", null, category.Id);

        Assert.Throws<ArgumentException>(action);
    }

    [Fact]
    public void Deactivate_ThenActivate_TogglesStatus()
    {
        var category = Category.Create("Hosting");

        category.Deactivate();
        Assert.False(category.IsActive);

        category.Activate();
        Assert.True(category.IsActive);
    }
}
