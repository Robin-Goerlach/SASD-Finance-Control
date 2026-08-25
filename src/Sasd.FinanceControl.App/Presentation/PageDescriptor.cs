namespace Sasd.FinanceControl.App.Presentation;

/// <summary>
/// Describes one shell destination without coupling navigation decisions to a
/// concrete WinForms control.
/// </summary>
public sealed record PageDescriptor(
    NavigationTarget Target,
    string Title,
    string Description,
    string RoadmapPhase,
    bool IsImplemented);
