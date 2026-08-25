using System.Diagnostics;
using System.Text;

namespace Sasd.FinanceControl.App.Services;

/// <summary>
/// Provides a dependency-free fallback when normal logging or dependency
/// injection cannot be initialized.
/// </summary>
public static class StartupFailureReporter
{
    /// <summary>
    /// Writes a technical diagnostic to the temporary directory and shows a
    /// safe message to the user.
    /// </summary>
    /// <param name="exception">Startup exception to diagnose.</param>
    public static void Report(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var fallbackPath = Path.Combine(
            Path.GetTempPath(),
            $"SASD-Finance-Control-startup-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.log");

        var diagnosticWasWritten = TryWriteDiagnostic(fallbackPath, exception);
        var locationText = diagnosticWasWritten
            ? $"\n\nTechnische Details: {fallbackPath}"
            : string.Empty;

        MessageBox.Show(
            "SASD Finance Control konnte nicht gestartet werden. " +
            "Bitte prüfen Sie die Konfiguration und die Protokolldateien." +
            locationText,
            "Startfehler",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    private static bool TryWriteDiagnostic(string path, Exception exception)
    {
        try
        {
            var text = new StringBuilder()
                .AppendLine($"TimestampUtc: {DateTimeOffset.UtcNow:O}")
                .AppendLine($"Process: {Environment.ProcessPath}")
                .AppendLine($"BaseDirectory: {AppContext.BaseDirectory}")
                .AppendLine()
                .AppendLine(exception.ToString())
                .ToString();

            File.WriteAllText(path, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            return true;
        }
        catch (Exception diagnosticException)
        {
            // There is deliberately no dependency on the normal logger here;
            // this method exists specifically for cases in which logging failed
            // to initialize. Debug output is the last available diagnostic sink.
            Debug.WriteLine(diagnosticException);
            return false;
        }
    }
}
