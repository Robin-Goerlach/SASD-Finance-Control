using Xunit;
using Microsoft.Extensions.Logging.Abstractions;
using Sasd.FinanceControl.App.Configuration;
using Sasd.FinanceControl.App.Presentation;

namespace Sasd.FinanceControl.App.Tests;

public sealed class MainPresenterTests
{
    [Fact]
    public void Initialize_ShowsDashboardAndShellStatus()
    {
        // Arrange
        var view = new FakeMainView();
        var options = new FinanceControlOptions
        {
            EnvironmentName = "Test",
            DataRoot = Path.Combine(Path.GetTempPath(), "SasdFinanceControlPresenterTest"),
        };
        var paths = ApplicationPaths.Create(options);
        using var presenter = new MainPresenter(
            view,
            options,
            paths,
            NullLogger<MainPresenter>.Instance);

        // Act
        presenter.Initialize();

        // Assert
        Assert.NotNull(view.LastPage);
        Assert.Equal(NavigationTarget.Dashboard, view.LastPage!.Target);
        Assert.NotNull(view.LastStatus);
        Assert.Equal("Test", view.LastStatus!.EnvironmentName);
    }

    [Fact]
    public void NavigationRequested_AfterInitialization_ShowsRequestedPage()
    {
        // Arrange
        var view = new FakeMainView();
        var options = new FinanceControlOptions
        {
            DataRoot = Path.Combine(Path.GetTempPath(), "SasdFinanceControlPresenterTest"),
        };
        var paths = ApplicationPaths.Create(options);
        using var presenter = new MainPresenter(
            view,
            options,
            paths,
            NullLogger<MainPresenter>.Instance);
        presenter.Initialize();

        // Act
        view.RequestNavigation(NavigationTarget.Contracts);

        // Assert
        Assert.NotNull(view.LastPage);
        Assert.Equal(NavigationTarget.Contracts, view.LastPage!.Target);
    }

    private sealed class FakeMainView : IMainView
    {
        public event EventHandler<NavigationRequestedEventArgs>? NavigationRequested;

        public PageDescriptor? LastPage { get; private set; }

        public ShellStatus? LastStatus { get; private set; }

        public void ShowPage(PageDescriptor page)
        {
            LastPage = page;
        }

        public void SetShellStatus(ShellStatus status)
        {
            LastStatus = status;
        }

        public void RequestNavigation(NavigationTarget target)
        {
            NavigationRequested?.Invoke(this, new NavigationRequestedEventArgs(target));
        }
    }
}
