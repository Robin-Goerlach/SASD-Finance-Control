namespace Sasd.FinanceControl.Application.Operations;

/// <summary>
/// Describes the local files that form one operational Finance Control installation.
/// </summary>
/// <remarks>
/// The application layer intentionally receives resolved paths instead of knowing
/// how the WinForms host calculates LocalAppData or executable directories.
/// </remarks>
public sealed record OperationalBackupPaths(
    string DataRoot,
    string DatabaseFilePath,
    string DocumentDirectory,
    string LogDirectory,
    string BackupDirectory,
    string ApplicationSettingsFilePath,
    string? UserSettingsFilePath);

/// <summary>
/// Controls optional content and retention for a newly created backup.
/// </summary>
public sealed record BackupCreationOptions(
    bool IncludeLogs,
    int RetentionCount)
{
    /// <summary>
    /// Validates options before any filesystem changes occur.
    /// </summary>
    public void Validate()
    {
        if (RetentionCount is < 1 or > 1000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(RetentionCount),
                RetentionCount,
                "Backup retention must be between 1 and 1000 archives.");
        }
    }
}

/// <summary>
/// Lightweight metadata used to list local backup archives.
/// </summary>
public sealed record BackupArchiveInfo(
    string FileName,
    string FullPath,
    DateTimeOffset CreatedAtUtc,
    long FileSizeBytes);

/// <summary>
/// Result returned after a backup has been created successfully.
/// </summary>
public sealed record BackupCreationResult(
    BackupArchiveInfo Archive,
    int IncludedFileCount,
    long UncompressedBytes,
    int DeletedByRetention);

/// <summary>
/// Result of validating a backup archive and every payload hash in its manifest.
/// </summary>
public sealed record BackupVerificationResult(
    bool IsValid,
    string ArchivePath,
    DateTimeOffset? CreatedAtUtc,
    int VerifiedFileCount,
    IReadOnlyList<string> Errors)
{
    /// <summary>Creates a failed verification result for a single top-level error.</summary>
    public static BackupVerificationResult Invalid(string archivePath, string error)
        => new(false, archivePath, null, 0, new[] { error });
}
