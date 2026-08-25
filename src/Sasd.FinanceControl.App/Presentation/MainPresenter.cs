using System.Reflection;
using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.App.Configuration;

namespace Sasd.FinanceControl.App.Presentation;

/// <summary>
/// Coordinates the main-window presentation without embedding business logic in
/// WinForms event handlers.
/// </summary>
public sealed class MainPresenter : IDisposable
{
    private readonly IMainView _view;
    private readonly FinanceControlOptions _options;
    private readonly ApplicationPaths _paths;
    private readonly ILogger<MainPresenter> _logger;
    private bool _initialized;

    /// <summary>Initializes the presenter and its dependencies.</summary>
    public MainPresenter(
        IMainView view,
        FinanceControlOptions options,
        ApplicationPaths paths,
        ILogger<MainPresenter> logger)
    {
        _view = view;
        _options = options;
        _paths = paths;
        _logger = logger;
    }

    /// <summary>
    /// Connects view events and displays the initial dashboard.
    /// </summary>
    public void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        _view.NavigationRequested += OnNavigationRequested;
        _view.SetShellStatus(CreateShellStatus());
        NavigateTo(NavigationTarget.Dashboard);
        _initialized = true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (!_initialized)
        {
            return;
        }

        _view.NavigationRequested -= OnNavigationRequested;
        _initialized = false;
        GC.SuppressFinalize(this);
    }

    private void OnNavigationRequested(object? sender, NavigationRequestedEventArgs e)
    {
        NavigateTo(e.Target);
    }

    private void NavigateTo(NavigationTarget target)
    {
        var page = NavigationCatalog.Get(target);

        _logger.LogDebug(
            "Navigating to {NavigationTarget}. Implemented={IsImplemented}",
            target,
            page.IsImplemented);

        _view.ShowPage(page);
    }

    private ShellStatus CreateShellStatus()
    {
        var version = Assembly.GetEntryAssembly()?.GetName().Version;
        var versionText = version is null
            ? "unknown"
            : $"{version.Major}.{version.Minor}.{Math.Max(version.Build, 0)}";

        return new ShellStatus(
            versionText,
            _options.EnvironmentName,
            _paths.DataRoot,
            _paths.LogDirectory);
    }
}
