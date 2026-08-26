using Xunit;
using System.Reflection;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.App.Presentation;
using Sasd.FinanceControl.Domain.Entities;
using Sasd.FinanceControl.Infrastructure.Time;
using Sasd.FinanceControl.Import;

namespace Sasd.FinanceControl.Architecture.Tests;

public sealed class LayerDependencyTests
{
    [Fact]
    public void Domain_DoesNotReferenceHigherLayers()
    {
        var references = GetReferenceNames(typeof(Supplier).Assembly);

        Assert.DoesNotContain("Sasd.FinanceControl.Application", references);
        Assert.DoesNotContain("Sasd.FinanceControl.Infrastructure", references);
        Assert.DoesNotContain("Sasd.FinanceControl.App", references);
        Assert.DoesNotContain("Sasd.FinanceControl.Import", references);
        Assert.DoesNotContain("Sasd.FinanceControl.Export", references);
    }

    [Fact]
    public void Application_DoesNotReferenceInfrastructureOrUi()
    {
        var references = GetReferenceNames(typeof(IApplicationClock).Assembly);

        Assert.DoesNotContain("Sasd.FinanceControl.Infrastructure", references);
        Assert.DoesNotContain("Sasd.FinanceControl.App", references);
        Assert.DoesNotContain("Sasd.FinanceControl.Import", references);
        Assert.DoesNotContain("Sasd.FinanceControl.Export", references);
    }

    [Fact]
    public void Infrastructure_DoesNotReferenceDesktopUi()
    {
        var references = GetReferenceNames(typeof(SystemApplicationClock).Assembly);

        Assert.DoesNotContain("Sasd.FinanceControl.App", references);
    }

    [Fact]
    public void ImportAdapter_MayReferenceApplicationButApplicationDoesNotReferenceImport()
    {
        var importReferences = GetReferenceNames(typeof(ImportAssemblyMarker).Assembly);
        var applicationReferences = GetReferenceNames(typeof(IApplicationClock).Assembly);

        Assert.Contains("Sasd.FinanceControl.Application", importReferences);
        Assert.DoesNotContain("Sasd.FinanceControl.Import", applicationReferences);
    }

    [Fact]
    public void DesktopHost_MayReferenceApplicationAndInfrastructure()
    {
        var references = GetReferenceNames(typeof(MainPresenter).Assembly);

        Assert.Contains("Sasd.FinanceControl.Application", references);
        Assert.Contains("Sasd.FinanceControl.Infrastructure", references);
    }

    private static HashSet<string> GetReferenceNames(Assembly assembly)
    {
        return assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .ToHashSet(StringComparer.Ordinal);
    }
}
