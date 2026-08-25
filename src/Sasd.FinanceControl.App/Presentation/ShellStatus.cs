namespace Sasd.FinanceControl.App.Presentation;

/// <summary>
/// Contains non-financial operational information displayed in the shell.
/// </summary>
public sealed record ShellStatus(
    string ApplicationVersion,
    string EnvironmentName,
    string DataDirectory,
    string LogDirectory);
