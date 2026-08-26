using Sasd.FinanceControl.App.Presentation;
using Xunit;

namespace Sasd.FinanceControl.App.Tests;

public sealed class NavigationCatalogTests
{
    [Fact]
    public void Get_Dashboard_ReturnsImplementedMilestoneSixPage()
    {
        var page = NavigationCatalog.Get(NavigationTarget.Dashboard);

        Assert.Equal("Dashboard", page.Title);
        Assert.True(page.IsImplemented);
        Assert.Equal("Milestone 6", page.RoadmapPhase);
    }

    [Theory]
    [InlineData(NavigationTarget.Suppliers)]
    [InlineData(NavigationTarget.Categories)]
    [InlineData(NavigationTarget.Banking)]
    [InlineData(NavigationTarget.Payments)]
    public void Get_MasterDataPage_IsImplemented(NavigationTarget target)
    {
        var page = NavigationCatalog.Get(target);

        Assert.True(page.IsImplemented);
    }

    [Fact]
    public void Get_Banking_IsImplementedInPhaseFour()
    {
        var page = NavigationCatalog.Get(NavigationTarget.Banking);

        Assert.True(page.IsImplemented);
        Assert.Equal("Banking", page.Title);
        Assert.Contains("Phase 4", page.RoadmapPhase);
    }

    [Fact]
    public void Get_Contracts_IsImplementedInPhaseSix()
    {
        var page = NavigationCatalog.Get(NavigationTarget.Contracts);

        Assert.True(page.IsImplemented);
        Assert.Equal("Verträge & Abos", page.Title);
        Assert.Contains("Phase 6", page.RoadmapPhase);
    }

    [Fact]
    public void Get_PaymentAssignments_IsImplementedInPhaseFive()
    {
        var page = NavigationCatalog.Get(NavigationTarget.Payments);

        Assert.True(page.IsImplemented);
        Assert.Equal("Zahlungszuordnung", page.Title);
        Assert.Contains("Phase 5", page.RoadmapPhase);
    }


    [Fact]
    public void Get_Documents_IsImplementedInMilestoneThree()
    {
        var page = NavigationCatalog.Get(NavigationTarget.Documents);

        Assert.True(page.IsImplemented);
        Assert.Contains("Phase 3", page.RoadmapPhase);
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
