using Xunit;
using Sasd.FinanceControl.App.Presentation;

namespace Sasd.FinanceControl.App.Tests;

public sealed class NavigationCatalogTests
{
    [Fact]
    public void Get_Dashboard_ReturnsImplementedMilestoneOnePage()
    {
        var page = NavigationCatalog.Get(NavigationTarget.Dashboard);

        Assert.Equal("Dashboard", page.Title);
        Assert.True(page.IsImplemented);
        Assert.Equal("Milestone 1", page.RoadmapPhase);
    }

    [Fact]
    public void Get_Invoices_LeavesDomainForLaterRoadmapPhase()
    {
        var page = NavigationCatalog.Get(NavigationTarget.Invoices);

        Assert.False(page.IsImplemented);
        Assert.Contains("Phase 8", page.RoadmapPhase);
    }

    [Fact]
    public void Get_UnknownEnumValue_ThrowsArgumentOutOfRangeException()
    {
        var action = () => NavigationCatalog.Get((NavigationTarget)999);

        Assert.Throws<ArgumentOutOfRangeException>(action);
    }
}
