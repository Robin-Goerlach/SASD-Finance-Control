using System.Security.Cryptography;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Documents;

/// <summary>
/// Stores immutable document bytes in a content-addressed local directory tree.
/// </summary>
/// <remarks>
/// A SHA-256 digest determines the final file name and two directory levels.
/// This avoids user-controlled archive names, distributes large archives across
/// directories and makes accidental duplicate copies naturally converge.
/// </remarks>
public sealed class FileSystemDocumentStorage : IDocumentStorage
{
    private readonly string _archiveRoot;
    private readonly string _archiveRootWithSeparator;

    /// <summary>Initializes storage below an absolute archive root.</summary>
    public FileSystemDocumentStorage(string archiveRoot)
    {
        if (string.IsNullOrWhiteSpace(archiveRoot))
        {
            throw new ArgumentException("An archive root is required.", nameof(archiveRoot));
        }

        _archiveRoot = Path.GetFullPath(archiveRoot);
        _archiveRootWithSeparator = _archiveRoot.EndsWith(Path.DirectorySeparatorChar)
            ? _archiveRoot
            : _archiveRoot + Path.DirectorySeparatorChar;
        Directory.CreateDirectory(_archiveRoot);
    }

    /// <inheritdoc />
    public async Task<DocumentFileInspection> InspectSourceAsync(
        string sourceFilePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath))
        {
            throw new DocumentSourceFileException("Es wurde keine Quelldatei ausgewählt.");
        }

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(sourceFilePath);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new DocumentSourceFileException("Der Pfad der Quelldatei ist ungültig.", exception);
        }

        if (!File.Exists(fullPath))
        {
            throw new DocumentSourceFileException("Die ausgewählte Quelldatei existiert nicht mehr.");
        }

        try
        {
            await using var stream = new FileStream(
                fullPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 128 * 1024,
                useAsync: true);

            if (stream.Length <= 0)
            {
                throw new DocumentSourceFileException("Leere Dateien werden nicht als Geschäftsdokument archiviert.");
            }

            var hash = await CalculateSha256Async(stream, cancellationToken).ConfigureAwait(false);
            var originalFileName = Path.GetFileName(fullPath)
                ?? throw new DocumentSourceFileException("Der Dateiname der Quelldatei konnte nicht bestimmt werden.");
            var extension = NormalizeExtension(Path.GetExtension(originalFileName));

            return new DocumentFileInspection(
                fullPath,
                originalFileName,
                GetMimeType(extension),
                stream.Length,
                hash,
                extension);
        }
        catch (DocumentSourceFileException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new DocumentSourceFileException(
                "Die Quelldatei konnte nicht stabil gelesen werden. Sie ist eventuell gesperrt oder nicht zugreifbar.",
                exception);
        }
    }

    /// <inheritdoc />
    public async Task<StoredDocumentFile> StoreImmutableAsync(
        DocumentFileInspection inspection,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inspection);
        ValidateSha256(inspection.Sha256Hash);

        // The content hash itself becomes the managed file name. The extension
        // is retained only for convenient opening with normal desktop software.
        var storedFileName = inspection.Sha256Hash + inspection.Extension;
        var relativePath = string.Join(
            '/',
            inspection.Sha256Hash[..2],
            inspection.Sha256Hash.Substring(2, 2),
            storedFileName);
        var destination = ResolveAbsolutePath(relativePath);
        var destinationDirectory = Path.GetDirectoryName(destination)
            ?? throw new InvalidOperationException("The archive destination has no parent directory.");
        Directory.CreateDirectory(destinationDirectory);

        if (File.Exists(destination))
        {
            await EnsureExistingContentMatchesAsync(destination, inspection, cancellationToken).ConfigureAwait(false);
            ProtectReadOnly(destination);
            return new StoredDocumentFile(storedFileName, relativePath);
        }

        var temporaryPath = Path.Combine(destinationDirectory, $".{Guid.NewGuid():N}.importing");
        try
        {
            await CopySourceToTemporaryFileAsync(
                inspection.AbsoluteSourcePath,
                temporaryPath,
                cancellationToken).ConfigureAwait(false);

            await EnsureExistingContentMatchesAsync(temporaryPath, inspection, cancellationToken).ConfigureAwait(false);

            try
            {
                File.Move(temporaryPath, destination, overwrite: false);
            }
            catch (IOException) when (File.Exists(destination))
            {
                // Another writer may have completed the same content-addressed
                // file between our existence test and the move. Verify instead
                // of overwriting any existing archive bytes.
                await EnsureExistingContentMatchesAsync(destination, inspection, cancellationToken).ConfigureAwait(false);
            }

            ProtectReadOnly(destination);
            return new StoredDocumentFile(storedFileName, relativePath);
        }
        catch (DocumentSourceFileException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new DocumentSourceFileException("Das Dokument konnte nicht in das Archiv kopiert werden.", exception);
        }
        finally
        {
            TryDeleteTemporaryFile(temporaryPath);
        }
    }

    /// <inheritdoc />
    public async Task<DocumentStorageVerification> VerifyIntegrityAsync(
        ArchivedDocument document,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        var path = ResolveAbsolutePath(document.RelativeStoragePath);
        if (!File.Exists(path))
        {
            return new DocumentStorageVerification(
                DocumentIntegrityState.Missing,
                path,
                ActualFileSize: null,
                ActualSha256Hash: null);
        }

        try
        {
            await using var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 128 * 1024,
                useAsync: true);
            var actualSize = stream.Length;
            var actualHash = await CalculateSha256Async(stream, cancellationToken).ConfigureAwait(false);
            var state = actualSize == document.FileSize
                        && string.Equals(actualHash, document.Sha256Hash, StringComparison.OrdinalIgnoreCase)
                ? DocumentIntegrityState.Intact
                : DocumentIntegrityState.Modified;

            return new DocumentStorageVerification(state, path, actualSize, actualHash);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new DocumentSourceFileException("Die archivierte Datei konnte nicht zur Integritätsprüfung gelesen werden.", exception);
        }
    }

    /// <inheritdoc />
    public string ResolveAbsolutePath(string relativeStoragePath)
    {
        if (string.IsNullOrWhiteSpace(relativeStoragePath) || Path.IsPathRooted(relativeStoragePath))
        {
            throw new ArgumentException("An archive-relative path is required.", nameof(relativeStoragePath));
        }

        var platformRelative = relativeStoragePath.Replace('/', Path.DirectorySeparatorChar);
        var candidate = Path.GetFullPath(Path.Combine(_archiveRoot, platformRelative));

        if (!candidate.StartsWith(_archiveRootWithSeparator, GetPathComparison()))
        {
            throw new InvalidOperationException("The document path escapes the configured archive root.");
        }

        return candidate;
    }

    private static async Task CopySourceToTemporaryFileAsync(
        string sourcePath,
        string temporaryPath,
        CancellationToken cancellationToken)
    {
        await using var source = new FileStream(
            sourcePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 128 * 1024,
            useAsync: true);
        await using var destination = new FileStream(
            temporaryPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 128 * 1024,
            useAsync: true);
        await source.CopyToAsync(destination, 128 * 1024, cancellationToken).ConfigureAwait(false);
        await destination.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task EnsureExistingContentMatchesAsync(
        string path,
        DocumentFileInspection inspection,
        CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 128 * 1024,
            useAsync: true);
        var actualLength = stream.Length;
        var actualHash = await CalculateSha256Async(stream, cancellationToken).ConfigureAwait(false);
        if (actualLength != inspection.FileSize
            || !string.Equals(actualHash, inspection.Sha256Hash, StringComparison.OrdinalIgnoreCase))
        {
            throw new DocumentSourceFileException(
                "Die Quelldatei wurde während des Imports verändert oder am Ziel liegt unerwarteter Inhalt.");
        }
    }

    private static async Task<string> CalculateSha256Async(Stream stream, CancellationToken cancellationToken)
    {
        var digest = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(digest).ToLowerInvariant();
    }

    private static void ProtectReadOnly(string path)
    {
        var attributes = File.GetAttributes(path);
        if ((attributes & FileAttributes.ReadOnly) == 0)
        {
            File.SetAttributes(path, attributes | FileAttributes.ReadOnly);
        }
    }

    private static void TryDeleteTemporaryFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Import cleanup is best effort. A failed cleanup must not mask the
            // original exception; orphan temporary files can be diagnosed by
            // their distinctive .importing suffix.
        }
    }

    private static string NormalizeExtension(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
        {
            return string.Empty;
        }

        var normalized = extension.Trim().ToLowerInvariant();
        if (normalized.Length > 20 || normalized.Any(character => !char.IsLetterOrDigit(character) && character != '.'))
        {
            return string.Empty;
        }

        return normalized;
    }

    private static string GetMimeType(string extension)
        => extension switch
        {
            ".pdf" => "application/pdf",
            ".xml" => "application/xml",
            ".txt" => "text/plain",
            ".csv" => "text/csv",
            ".html" or ".htm" => "text/html",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".tif" or ".tiff" => "image/tiff",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".eml" => "message/rfc822",
            ".zip" => "application/zip",
            _ => "application/octet-stream",
        };

    private static void ValidateSha256(string sha256Hash)
    {
        if (sha256Hash.Length != 64 || sha256Hash.Any(character => !Uri.IsHexDigit(character)))
        {
            throw new ArgumentException("A valid SHA-256 digest is required.", nameof(sha256Hash));
        }
    }

    private static StringComparison GetPathComparison()
        => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
}
