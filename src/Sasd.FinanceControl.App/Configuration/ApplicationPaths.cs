namespace Sasd.FinanceControl.App.Configuration;

/// <summary>
/// Contains the resolved writable directories used by the desktop application.
/// </summary>
public sealed class ApplicationPaths
{
    private ApplicationPaths(
        string dataRoot,
        string databaseDirectory,
        string logDirectory,
        string documentDirectory,
        string backupDirectory)
    {
        DataRoot = dataRoot;
        DatabaseDirectory = databaseDirectory;
        LogDirectory = logDirectory;
        DocumentDirectory = documentDirectory;
        BackupDirectory = backupDirectory;
    }

    /// <summary>Gets the application's writable root directory.</summary>
    public string DataRoot { get; }

    /// <summary>Gets the database directory.</summary>
    public string DatabaseDirectory { get; }

    /// <summary>Gets the SQLite database file used by the local application.</summary>
    public string DatabaseFilePath => Path.Combine(DatabaseDirectory, "finance-control.db");

    /// <summary>Gets the structured log directory.</summary>
    public string LogDirectory { get; }

    /// <summary>Gets the managed immutable document archive directory.</summary>
    public string DocumentDirectory { get; }

    /// <summary>Gets the directory for verified operational backup ZIP files.</summary>
    public string BackupDirectory { get; }

    /// <summary>
    /// Resolves all application paths from validated options.
    /// </summary>
    /// <param name="options">Validated startup options.</param>
    /// <returns>Resolved application directories.</returns>
    public static ApplicationPaths Create(FinanceControlOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var dataRoot = string.IsNullOrWhiteSpace(options.DataRoot)
            ? GetDefaultDataRoot()
            : Path.GetFullPath(Environment.ExpandEnvironmentVariables(options.DataRoot));

        return new ApplicationPaths(
            dataRoot,
            Path.Combine(dataRoot, "data"),
            Path.Combine(dataRoot, "logs"),
            Path.Combine(dataRoot, "documents"),
            Path.Combine(dataRoot, "backups"));
    }

    /// <summary>
    /// Creates the directories needed for a predictable application startup.
    /// </summary>
    /// <remarks>
    /// SQLite remains below <see cref="DatabaseDirectory"/>. Milestone 3 and later use
    /// <see cref="DocumentDirectory"/> for immutable content-addressed files; Milestone 11
    /// uses <see cref="BackupDirectory"/> for verified operational backup ZIP files.
    /// </remarks>
    public void EnsureDirectoriesExist()
    {
        Directory.CreateDirectory(DataRoot);
        Directory.CreateDirectory(DatabaseDirectory);
        Directory.CreateDirectory(LogDirectory);
        Directory.CreateDirectory(DocumentDirectory);
        Directory.CreateDirectory(BackupDirectory);
    }

    private static string GetDefaultDataRoot()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(localAppData))
        {
            throw new ConfigurationValidationException(
                "The operating system did not provide a LocalApplicationData directory.");
        }

        return Path.Combine(localAppData, "SASD", "FinanceControl");
    }
}
