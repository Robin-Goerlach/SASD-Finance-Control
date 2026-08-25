using Microsoft.Extensions.Logging;

namespace Sasd.FinanceControl.App.Services;

/// <summary>
/// Establishes the last-resort error boundaries for the desktop process.
/// </summary>
/// <remarks>
/// Expected validation and business failures should be handled close to their
/// use case. This class is deliberately reserved for unexpected failures that
/// reach a process or UI boundary.
/// </remarks>
public sealed class GlobalExceptionHandler : IDisposable
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IUserNotificationService _notifications;
    private bool _registered;

    /// <summary>Initializes the global exception boundary.</summary>
    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IUserNotificationService notifications)
    {
        _logger = logger;
        _notifications = notifications;
    }

    /// <summary>
    /// Subscribes to WinForms, AppDomain and unobserved-task exception events.
    /// </summary>
    public void Register()
    {
        if (_registered)
        {
            return;
        }

        System.Windows.Forms.Application.ThreadException += OnThreadException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        _registered = true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (!_registered)
        {
            return;
        }

        System.Windows.Forms.Application.ThreadException -= OnThreadException;
        AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
        _registered = false;
        GC.SuppressFinalize(this);
    }

    private void OnThreadException(object sender, ThreadExceptionEventArgs e)
    {
        _logger.LogError(e.Exception, "Unhandled exception reached the WinForms UI boundary.");
        _notifications.ShowError(
            "Unerwarteter Fehler",
            "Es ist ein unerwarteter Fehler aufgetreten. Details wurden protokolliert.");
    }

    private void OnUnhandledException(object? sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            _logger.LogCritical(
                exception,
                "Unhandled process exception. IsTerminating={IsTerminating}",
                e.IsTerminating);
            return;
        }

        _logger.LogCritical(
            "Unhandled non-Exception object reached the process boundary. IsTerminating={IsTerminating}",
            e.IsTerminating);
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _logger.LogError(e.Exception, "An unobserved Task exception reached the process boundary.");

        // The exception is already logged at the process boundary. Marking it as
        // observed prevents a background Task finalizer from destabilizing the
        // desktop process after the original operation has completed.
        e.SetObserved();
    }
}
