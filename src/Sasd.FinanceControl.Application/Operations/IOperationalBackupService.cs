namespace Sasd.FinanceControl.Application.Operations;

/// <summary>
/// Creates and verifies local operational backups without exposing concrete ZIP
/// or SQLite implementation details to the desktop user interface.
/// </summary>
public interface IOperationalBackupService
{
    /// <summary>Creates one self-contained backup archive.</summary>
    Task<BackupCreationResult> CreateBackupAsync(
        BackupCreationOptions options,
        CancellationToken cancellationToken = default);

    /// <summary>Lists recognized backup archives, newest first.</summary>
    Task<IReadOnlyList<BackupArchiveInfo>> GetBackupsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Verifies the manifest and SHA-256 hash of every archived payload file.</summary>
    Task<BackupVerificationResult> VerifyBackupAsync(
        string archivePath,
        CancellationToken cancellationToken = default);
}
