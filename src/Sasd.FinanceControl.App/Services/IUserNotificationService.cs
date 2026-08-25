namespace Sasd.FinanceControl.App.Services;

/// <summary>
/// Displays safe, user-facing notifications without exposing technical details.
/// </summary>
public interface IUserNotificationService
{
    /// <summary>Displays an informational message.</summary>
    void ShowInformation(string title, string message);

    /// <summary>Displays a recoverable error message.</summary>
    void ShowError(string title, string message);
}
