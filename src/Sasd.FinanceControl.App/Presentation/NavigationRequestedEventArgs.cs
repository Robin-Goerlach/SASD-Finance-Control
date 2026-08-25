namespace Sasd.FinanceControl.App.Presentation;

/// <summary>
/// Carries a user-requested top-level navigation target from the view to the
/// presenter.
/// </summary>
public sealed class NavigationRequestedEventArgs : EventArgs
{
    /// <summary>Initializes the event arguments.</summary>
    public NavigationRequestedEventArgs(NavigationTarget target)
    {
        Target = target;
    }

    /// <summary>Gets the requested destination.</summary>
    public NavigationTarget Target { get; }
}
