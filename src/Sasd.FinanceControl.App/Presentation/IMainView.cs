namespace Sasd.FinanceControl.App.Presentation;

/// <summary>
/// Abstraction of the main window used by <see cref="MainPresenter"/>.
/// </summary>
/// <remarks>
/// The presenter can be tested without instantiating a real WinForms form. The
/// interface intentionally exposes only presentation operations and user
/// navigation events.
/// </remarks>
public interface IMainView
{
    /// <summary>Raised when the user selects a top-level destination.</summary>
    event EventHandler<NavigationRequestedEventArgs>? NavigationRequested;

    /// <summary>Displays a top-level page or placeholder.</summary>
    void ShowPage(PageDescriptor page);

    /// <summary>Displays operational shell information.</summary>
    void SetShellStatus(ShellStatus status);
}
