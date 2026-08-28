using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Sasd.FinanceControl.App.Configuration;

/// <summary>
/// Editable, non-secret user settings that become active after the next restart.
/// </summary>
public sealed record UserSettingsUpdate(
    string EnvironmentName,
    bool SingleInstance,
    LogLevel MinimumLogLevel,
    bool IncludeLogsInBackup,
    int BackupRetentionCount);

/// <summary>
/// Persists safe per-user operational settings without modifying the deployed
/// appsettings.json file or storing credentials.
/// </summary>
public sealed class UserSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    private readonly FinanceControlOptions _currentOptions;
    private readonly ILogger<UserSettingsService> _logger;

    /// <summary>Initializes the settings writer.</summary>
    public UserSettingsService(
        FinanceControlOptions currentOptions,
        ILogger<UserSettingsService> logger)
    {
        _currentOptions = currentOptions ?? throw new ArgumentNullException(nameof(currentOptions));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>Returns the values currently active in this application process.</summary>
    public UserSettingsUpdate GetCurrent()
        => new(
            _currentOptions.EnvironmentName,
            _currentOptions.SingleInstance,
            _currentOptions.MinimumLogLevel,
            _currentOptions.IncludeLogsInBackup,
            _currentOptions.BackupRetentionCount);

    /// <summary>
    /// Writes the supplied values atomically to the writable per-user settings file.
    /// </summary>
    /// <remarks>
    /// Startup options are intentionally not mutated in memory. This makes it
    /// explicit that logging/single-instance behavior changes only on restart.
    /// </remarks>
    public async Task SaveAsync(
        UserSettingsUpdate update,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        Validate(update);

        var targetPath = ConfigurationLoader.UserSettingsFilePath;
        var directory = Path.GetDirectoryName(targetPath)
            ?? throw new InvalidOperationException("The user settings path has no parent directory.");
        Directory.CreateDirectory(directory);

        var temporaryPath = targetPath + ".tmp-" + Guid.NewGuid().ToString("N");
        var document = new UserSettingsDocument(
            new FinanceControlUserSettings(
                update.EnvironmentName.Trim(),
                update.SingleInstance,
                update.MinimumLogLevel.ToString(),
                update.IncludeLogsInBackup,
                update.BackupRetentionCount));

        try
        {
            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 16 * 1024,
                useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, document, JsonOptions, cancellationToken)
                    .ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            File.Move(temporaryPath, targetPath, overwrite: true);
            _logger.LogInformation("User settings saved to {SettingsFile}. Changes apply after restart.", targetPath);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static void Validate(UserSettingsUpdate update)
    {
        if (string.IsNullOrWhiteSpace(update.EnvironmentName))
        {
            throw new ArgumentException("Die Umgebungsbezeichnung darf nicht leer sein.", nameof(update));
        }

        if (update.MinimumLogLevel == LogLevel.None)
        {
            throw new ArgumentException("Das Log-Level 'None' ist aus Nachvollziehbarkeitsgründen nicht zulässig.", nameof(update));
        }

        if (update.BackupRetentionCount is < 1 or > 1000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(update),
                update.BackupRetentionCount,
                "Die Anzahl aufzubewahrender Backups muss zwischen 1 und 1000 liegen.");
        }
    }

    private sealed record UserSettingsDocument(FinanceControlUserSettings FinanceControl);

    private sealed record FinanceControlUserSettings(
        string EnvironmentName,
        bool SingleInstance,
        string MinimumLogLevel,
        bool IncludeLogsInBackup,
        int BackupRetentionCount);
}
