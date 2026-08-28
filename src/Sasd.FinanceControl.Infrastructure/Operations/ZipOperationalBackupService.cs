using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.Operations;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Infrastructure.Persistence;

namespace Sasd.FinanceControl.Infrastructure.Operations;

/// <summary>
/// Creates self-contained ZIP backups containing a consistent SQLite snapshot,
/// the immutable document archive, operational configuration and optionally logs.
/// </summary>
/// <remarks>
/// The live SQLite file is never copied directly. SQLite's backup API creates a
/// transactionally consistent snapshot even when the application uses WAL mode.
/// Every payload entry is SHA-256 hashed while it is written and described by a
/// manifest that can later be verified independently.
/// </remarks>
public sealed class ZipOperationalBackupService : IOperationalBackupService
{
    private const string BackupFilePrefix = "SASD-Finance-Control-backup-";
    private const string ManifestEntryName = "manifest.json";
    private static readonly JsonSerializerOptions ManifestJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private readonly OperationalBackupPaths _paths;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IApplicationClock _clock;
    private readonly ILogger<ZipOperationalBackupService> _logger;

    /// <summary>Initializes the backup service.</summary>
    public ZipOperationalBackupService(
        OperationalBackupPaths paths,
        SqliteConnectionFactory connectionFactory,
        IApplicationClock clock,
        ILogger<ZipOperationalBackupService> logger)
    {
        _paths = paths ?? throw new ArgumentNullException(nameof(paths));
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        ValidateResolvedPaths(_paths);
    }

    /// <inheritdoc />
    public async Task<BackupCreationResult> CreateBackupAsync(
        BackupCreationOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();
        cancellationToken.ThrowIfCancellationRequested();

        Directory.CreateDirectory(_paths.BackupDirectory);

        var createdAtUtc = _clock.UtcNow.ToUniversalTime();
        var timestamp = createdAtUtc.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
        var archiveName = BackupFilePrefix + timestamp + ".zip";
        var archivePath = EnsureUniqueArchivePath(Path.Combine(_paths.BackupDirectory, archiveName));
        var temporaryDatabasePath = Path.Combine(
            _paths.BackupDirectory,
            $".backup-snapshot-{Guid.NewGuid():N}.db");
        var partialArchivePath = archivePath + ".partial";

        var manifestFiles = new List<BackupManifestFile>();
        long uncompressedBytes = 0;

        try
        {
            await CreateDatabaseSnapshotAsync(temporaryDatabasePath, cancellationToken).ConfigureAwait(false);

            await using (var fileStream = new FileStream(
                partialArchivePath,
                FileMode.CreateNew,
                FileAccess.ReadWrite,
                FileShare.None,
                bufferSize: 64 * 1024,
                useAsync: true))
            using (var archive = new ZipArchive(fileStream, ZipArchiveMode.Create, leaveOpen: false))
            {
                uncompressedBytes += await AddFileAsync(
                    archive,
                    temporaryDatabasePath,
                    "database/finance-control.db",
                    manifestFiles,
                    cancellationToken).ConfigureAwait(false);

                foreach (var documentPath in EnumerateFilesStable(_paths.DocumentDirectory))
                {
                    var relativePath = Path.GetRelativePath(_paths.DocumentDirectory, documentPath);
                    var entryPath = "documents/" + ToZipPath(relativePath);
                    uncompressedBytes += await AddFileAsync(
                        archive,
                        documentPath,
                        entryPath,
                        manifestFiles,
                        cancellationToken).ConfigureAwait(false);
                }

                if (File.Exists(_paths.ApplicationSettingsFilePath))
                {
                    uncompressedBytes += await AddFileAsync(
                        archive,
                        _paths.ApplicationSettingsFilePath,
                        "configuration/appsettings.json",
                        manifestFiles,
                        cancellationToken).ConfigureAwait(false);
                }

                if (!string.IsNullOrWhiteSpace(_paths.UserSettingsFilePath)
                    && File.Exists(_paths.UserSettingsFilePath))
                {
                    uncompressedBytes += await AddFileAsync(
                        archive,
                        _paths.UserSettingsFilePath,
                        "configuration/appsettings.User.json",
                        manifestFiles,
                        cancellationToken).ConfigureAwait(false);
                }

                if (options.IncludeLogs)
                {
                    foreach (var logPath in EnumerateFilesStable(_paths.LogDirectory))
                    {
                        var relativePath = Path.GetRelativePath(_paths.LogDirectory, logPath);
                        var entryPath = "logs/" + ToZipPath(relativePath);
                        uncompressedBytes += await AddFileAsync(
                            archive,
                            logPath,
                            entryPath,
                            manifestFiles,
                            cancellationToken).ConfigureAwait(false);
                    }
                }

                var manifest = new BackupManifest(
                    SchemaVersion: 1,
                    Product: "SASD Finance Control",
                    CreatedAtUtc: createdAtUtc,
                    IncludesLogs: options.IncludeLogs,
                    Files: manifestFiles.OrderBy(file => file.Path, StringComparer.Ordinal).ToArray());

                var manifestEntry = archive.CreateEntry(ManifestEntryName, CompressionLevel.Optimal);
                await using var manifestStream = manifestEntry.Open();
                await JsonSerializer.SerializeAsync(
                    manifestStream,
                    manifest,
                    ManifestJsonOptions,
                    cancellationToken).ConfigureAwait(false);
            }

            // A partial suffix prevents half-written archives from being mistaken
            // for valid backups. The rename is the publication point.
            File.Move(partialArchivePath, archivePath);

            // Read the published archive back before retention is allowed to remove
            // any older safety net. This catches ZIP/manifest/hash inconsistencies
            // caused by filesystem failures during finalization.
            var verification = await VerifyBackupAsync(archivePath, cancellationToken).ConfigureAwait(false);
            if (!verification.IsValid)
            {
                throw new InvalidDataException(
                    "The newly created backup failed its own verification: "
                    + string.Join("; ", verification.Errors));
            }

            var archiveInfo = new FileInfo(archivePath);
            var deletedByRetention = ApplyRetention(options.RetentionCount, archivePath);

            _logger.LogInformation(
                "Operational backup created. Archive={Archive}; Files={FileCount}; Bytes={Bytes}; RetentionDeleted={DeletedCount}",
                archivePath,
                manifestFiles.Count,
                uncompressedBytes,
                deletedByRetention);

            return new BackupCreationResult(
                new BackupArchiveInfo(
                    archiveInfo.Name,
                    archiveInfo.FullName,
                    createdAtUtc,
                    archiveInfo.Length),
                manifestFiles.Count,
                uncompressedBytes,
                deletedByRetention);
        }
        catch
        {
            TryDeleteFile(partialArchivePath);
            TryDeleteFile(archivePath);
            throw;
        }
        finally
        {
            TryDeleteFile(temporaryDatabasePath);
            TryDeleteFile(temporaryDatabasePath + "-wal");
            TryDeleteFile(temporaryDatabasePath + "-shm");
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<BackupArchiveInfo>> GetBackupsAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Directory.CreateDirectory(_paths.BackupDirectory);

        IReadOnlyList<BackupArchiveInfo> result = Directory
            .EnumerateFiles(_paths.BackupDirectory, BackupFilePrefix + "*.zip", SearchOption.TopDirectoryOnly)
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .ThenByDescending(file => file.Name, StringComparer.OrdinalIgnoreCase)
            .Select(file => new BackupArchiveInfo(
                file.Name,
                file.FullName,
                new DateTimeOffset(file.LastWriteTimeUtc, TimeSpan.Zero),
                file.Length))
            .ToArray();

        return Task.FromResult(result);
    }

    /// <inheritdoc />
    public async Task<BackupVerificationResult> VerifyBackupAsync(
        string archivePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(archivePath))
        {
            throw new ArgumentException("A backup archive path is required.", nameof(archivePath));
        }

        archivePath = Path.GetFullPath(archivePath);
        if (!File.Exists(archivePath))
        {
            return BackupVerificationResult.Invalid(archivePath, "Die Sicherungsdatei existiert nicht.");
        }

        var errors = new List<string>();
        var verifiedCount = 0;
        DateTimeOffset? createdAtUtc = null;

        try
        {
            await using var stream = new FileStream(
                archivePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 64 * 1024,
                useAsync: true);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false);

            var manifestEntries = archive.Entries
                .Where(entry => string.Equals(entry.FullName, ManifestEntryName, StringComparison.Ordinal))
                .ToArray();

            if (manifestEntries.Length != 1)
            {
                return BackupVerificationResult.Invalid(
                    archivePath,
                    "Das Archiv muss genau ein manifest.json enthalten.");
            }

            BackupManifest? manifest;
            await using (var manifestStream = manifestEntries[0].Open())
            {
                manifest = await JsonSerializer.DeserializeAsync<BackupManifest>(
                    manifestStream,
                    ManifestJsonOptions,
                    cancellationToken).ConfigureAwait(false);
            }

            if (manifest is null)
            {
                return BackupVerificationResult.Invalid(archivePath, "Das Backup-Manifest ist leer oder ungültig.");
            }

            createdAtUtc = manifest.CreatedAtUtc;
            if (manifest.Files is null)
            {
                return BackupVerificationResult.Invalid(archivePath, "Das Backup-Manifest enthält keine Dateiliste.");
            }

            if (manifest.SchemaVersion != 1)
            {
                errors.Add($"Unbekannte Manifest-Version {manifest.SchemaVersion}.");
            }

            var duplicateManifestPaths = manifest.Files
                .GroupBy(file => file.Path, StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToArray();
            foreach (var duplicate in duplicateManifestPaths)
            {
                errors.Add($"Manifest enthält den Pfad mehrfach: {duplicate}");
            }

            var payloadEntries = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
            foreach (var entry in archive.Entries.Where(
                         entry => !string.Equals(entry.FullName, ManifestEntryName, StringComparison.Ordinal)))
            {
                if (!IsSafeArchivePath(entry.FullName))
                {
                    errors.Add($"Unsicherer Archiveintrag: {entry.FullName}");
                    continue;
                }

                if (!payloadEntries.TryAdd(entry.FullName, entry))
                {
                    errors.Add($"Archiveintrag ist mehrfach vorhanden: {entry.FullName}");
                }
            }

            var manifestPaths = new HashSet<string>(manifest.Files.Select(file => file.Path), StringComparer.Ordinal);
            foreach (var unexpected in payloadEntries.Keys.Where(path => !manifestPaths.Contains(path)).OrderBy(path => path))
            {
                errors.Add($"Nicht im Manifest aufgeführter Archiveintrag: {unexpected}");
            }

            foreach (var file in manifest.Files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!payloadEntries.TryGetValue(file.Path, out var entry))
                {
                    errors.Add($"Im Archiv fehlt: {file.Path}");
                    continue;
                }

                if (entry.Length != file.Length)
                {
                    errors.Add($"Längenabweichung bei {file.Path}: erwartet {file.Length}, gefunden {entry.Length}.");
                    continue;
                }

                await using var entryStream = entry.Open();
                var actualHash = await ComputeSha256Async(entryStream, cancellationToken).ConfigureAwait(false);
                if (!string.Equals(actualHash, file.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add($"SHA-256 stimmt nicht für {file.Path}.");
                    continue;
                }

                verifiedCount++;
            }
        }
        catch (InvalidDataException exception)
        {
            errors.Add("Das ZIP-Archiv ist beschädigt: " + exception.Message);
        }
        catch (JsonException exception)
        {
            errors.Add("Das Backup-Manifest ist ungültig: " + exception.Message);
        }
        catch (IOException exception)
        {
            errors.Add("Die Sicherungsdatei konnte nicht vollständig gelesen werden: " + exception.Message);
        }

        return new BackupVerificationResult(
            errors.Count == 0,
            archivePath,
            createdAtUtc,
            verifiedCount,
            errors);
    }

    private async Task CreateDatabaseSnapshotAsync(
        string snapshotPath,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var source = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        var destinationBuilder = new SqliteConnectionStringBuilder
        {
            DataSource = snapshotPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
        };

        await using var destination = new SqliteConnection(destinationBuilder.ToString());
        await destination.OpenAsync(cancellationToken).ConfigureAwait(false);

        // Microsoft.Data.Sqlite exposes SQLite's online backup API as a synchronous
        // operation. It is intentionally short and gives us a consistent point-in-
        // time database image without copying live WAL/SHM files ourselves.
        source.BackupDatabase(destination);

        await using var integrityCommand = destination.CreateCommand();
        integrityCommand.CommandText = "PRAGMA integrity_check;";
        var integrityResult = Convert.ToString(
            await integrityCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false),
            CultureInfo.InvariantCulture);

        if (!string.Equals(integrityResult, "ok", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "SQLite rejected the backup snapshot during PRAGMA integrity_check: " + integrityResult);
        }
    }

    private static async Task<long> AddFileAsync(
        ZipArchive archive,
        string sourcePath,
        string entryPath,
        ICollection<BackupManifestFile> manifestFiles,
        CancellationToken cancellationToken)
    {
        entryPath = ToZipPath(entryPath);
        var entry = archive.CreateEntry(entryPath, CompressionLevel.Optimal);

        await using var source = new FileStream(
            sourcePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            bufferSize: 64 * 1024,
            useAsync: true);
        await using var destination = entry.Open();
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        var buffer = new byte[64 * 1024];
        long totalBytes = 0;
        while (true)
        {
            var bytesRead = await source.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)
                .ConfigureAwait(false);
            if (bytesRead == 0)
            {
                break;
            }

            hash.AppendData(buffer, 0, bytesRead);
            await destination.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken)
                .ConfigureAwait(false);
            totalBytes += bytesRead;
        }

        var sha256 = Convert.ToHexString(hash.GetHashAndReset());
        manifestFiles.Add(new BackupManifestFile(entryPath, totalBytes, sha256));
        return totalBytes;
    }

    private static async Task<string> ComputeSha256Async(
        Stream source,
        CancellationToken cancellationToken)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[64 * 1024];

        while (true)
        {
            var bytesRead = await source.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)
                .ConfigureAwait(false);
            if (bytesRead == 0)
            {
                break;
            }

            hash.AppendData(buffer, 0, bytesRead);
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private int ApplyRetention(int retentionCount, string currentArchivePath)
    {
        var deleted = 0;
        var files = Directory
            .EnumerateFiles(_paths.BackupDirectory, BackupFilePrefix + "*.zip", SearchOption.TopDirectoryOnly)
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .ThenByDescending(file => file.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (var file in files.Skip(retentionCount))
        {
            try
            {
                // Never remove the archive just published, even if file timestamps
                // were manipulated externally.
                if (string.Equals(file.FullName, currentArchivePath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                file.Delete();
                deleted++;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(
                    exception,
                    "Backup retention could not remove old archive {ArchivePath}.",
                    file.FullName);
            }
        }

        return deleted;
    }

    private static IEnumerable<string> EnumerateFilesStable(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return Array.Empty<string>();
        }

        return Directory
            .EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string EnsureUniqueArchivePath(string desiredPath)
    {
        if (!File.Exists(desiredPath) && !File.Exists(desiredPath + ".partial"))
        {
            return desiredPath;
        }

        var directory = Path.GetDirectoryName(desiredPath)
            ?? throw new InvalidOperationException("Backup path has no parent directory.");
        var baseName = Path.GetFileNameWithoutExtension(desiredPath);

        for (var suffix = 1; suffix <= 9999; suffix++)
        {
            var candidate = Path.Combine(directory, $"{baseName}-{suffix:D4}.zip");
            if (!File.Exists(candidate) && !File.Exists(candidate + ".partial"))
            {
                return candidate;
            }
        }

        throw new IOException("No unique backup archive name could be reserved.");
    }

    private static string ToZipPath(string path)
        => path.Replace('\\', '/').TrimStart('/');

    private static bool IsSafeArchivePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.StartsWith("/", StringComparison.Ordinal))
        {
            return false;
        }

        var segments = path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length > 0
            && segments.All(segment => segment != "." && segment != "..");
    }

    private static void ValidateResolvedPaths(OperationalBackupPaths paths)
    {
        var requiredPaths = new[]
        {
            paths.DataRoot,
            paths.DatabaseFilePath,
            paths.DocumentDirectory,
            paths.LogDirectory,
            paths.BackupDirectory,
            paths.ApplicationSettingsFilePath,
        };

        if (requiredPaths.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("All required operational backup paths must be resolved.", nameof(paths));
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.SetAttributes(path, FileAttributes.Normal);
                File.Delete(path);
            }
        }
        catch
        {
            // Cleanup must never hide the primary backup exception. A leftover
            // dot-prefixed snapshot/partial file is not considered a valid backup.
        }
    }

    private sealed record BackupManifest(
        int SchemaVersion,
        string Product,
        DateTimeOffset CreatedAtUtc,
        bool IncludesLogs,
        IReadOnlyList<BackupManifestFile> Files);

    private sealed record BackupManifestFile(
        string Path,
        long Length,
        string Sha256);
}
