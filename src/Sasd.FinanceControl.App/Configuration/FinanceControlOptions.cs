using Microsoft.Extensions.Logging;

namespace Sasd.FinanceControl.App.Configuration;

/// <summary>
/// Strongly typed startup settings for the desktop host.
/// </summary>
/// <remarks>
/// These values contain operational configuration only. Passwords, banking
/// credentials and other secrets must never be placed in this type or committed
/// to appsettings.json.
/// </remarks>
public sealed class FinanceControlOptions
{
    /// <summary>
    /// Gets or sets the product name shown in the shell.
    /// </summary>
    public string ApplicationName { get; set; } = "SASD Finance Control";

    /// <summary>
    /// Gets or sets a human-readable environment label such as Development,
    /// Test or Production.
    /// </summary>
    public string EnvironmentName { get; set; } = "Development";

    /// <summary>
    /// Gets or sets an optional absolute data directory.
    /// </summary>
    /// <remarks>
    /// An empty value selects the safe per-user default below LocalAppData.
    /// </remarks>
    public string DataRoot { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether only one application instance may run per user
    /// session.
    /// </summary>
    public bool SingleInstance { get; set; } = true;

    /// <summary>
    /// Gets or sets the minimum log level written to the JSONL log files.
    /// </summary>
    public LogLevel MinimumLogLevel { get; set; } = LogLevel.Information;

    /// <summary>
    /// Gets or sets whether structured application logs are included in operational backups.
    /// </summary>
    public bool IncludeLogsInBackup { get; set; } = true;

    /// <summary>
    /// Gets or sets how many completed operational backup ZIP files are retained locally.
    /// </summary>
    public int BackupRetentionCount { get; set; } = 20;
}
