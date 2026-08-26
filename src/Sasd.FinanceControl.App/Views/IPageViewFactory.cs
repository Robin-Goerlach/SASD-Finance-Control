using Sasd.FinanceControl.App.Presentation;

namespace Sasd.FinanceControl.App.Views;

/// <summary>
/// Creates the WinForms control for a top-level navigation destination.
/// </summary>
/// <remarks>
/// Keeping view creation behind this small factory prevents the main shell from
/// knowing concrete application services or repository implementations.
/// </remarks>
public interface IPageViewFactory
{
    /// <summary>Creates a fresh control for the requested page.</summary>
    Control Create(PageDescriptor page, ShellStatus? shellStatus);
}
