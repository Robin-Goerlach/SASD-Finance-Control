namespace Sasd.FinanceControl.App.Configuration;

/// <summary>
/// Signals a startup configuration that is syntactically readable but unsafe
/// or incomplete for the application.
/// </summary>
public sealed class ConfigurationValidationException : Exception
{
    /// <summary>
    /// Initializes the exception with a diagnostic message.
    /// </summary>
    /// <param name="message">Technical validation detail for logs.</param>
    public ConfigurationValidationException(string message)
        : base(message)
    {
    }
}
