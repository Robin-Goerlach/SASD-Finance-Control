using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Domain.Entities;
using Sasd.FinanceControl.Infrastructure.Documents;
using Xunit;

namespace Sasd.FinanceControl.Infrastructure.Tests;

public sealed class FileSystemDocumentStorageTests : IDisposable
{
    private readonly string _directory;
    private readonly string _sourceDirectory;
    private readonly string _archiveDirectory;

    public FileSystemDocumentStorageTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "SasdFinanceControlStorageTests", Guid.NewGuid().ToString("N"));
        _sourceDirectory = Path.Combine(_directory, "source");
        _archiveDirectory = Path.Combine(_directory, "archive");
        Directory.CreateDirectory(_sourceDirectory);
        Directory.CreateDirectory(_archiveDirectory);
    }

    [Fact]
    public async Task StoreImmutableAsync_UsesContentAddressAndVerifiesBytes()
    {
        var sourcePath = Path.Combine(_sourceDirectory, "Invoice.PDF");
        await File.WriteAllTextAsync(sourcePath, "Stable invoice content");
        var storage = new FileSystemDocumentStorage(_archiveDirectory);

        var inspection = await storage.InspectSourceAsync(sourcePath);
        var stored = await storage.StoreImmutableAsync(inspection);
        var document = ArchivedDocument.Create(
            DocumentType.Invoice,
            inspection.OriginalFileName,
            stored.StoredFileName,
            inspection.MimeType,
            inspection.FileSize,
            inspection.Sha256Hash,
            stored.RelativeStoragePath,
            null,
            null,
            null,
            DateTimeOffset.UtcNow);
        var verification = await storage.VerifyIntegrityAsync(document);

        Assert.Equal(DocumentIntegrityState.Intact, verification.State);
        Assert.Equal("application/pdf", inspection.MimeType);
        Assert.Contains(inspection.Sha256Hash, stored.StoredFileName);
        Assert.True(File.Exists(verification.AbsolutePath));
        Assert.True((File.GetAttributes(verification.AbsolutePath) & FileAttributes.ReadOnly) != 0);
    }

    [Fact]
    public async Task VerifyIntegrityAsync_ChangedArchiveFile_ReturnsModified()
    {
        var sourcePath = Path.Combine(_sourceDirectory, "contract.txt");
        await File.WriteAllTextAsync(sourcePath, "original");
        var storage = new FileSystemDocumentStorage(_archiveDirectory);
        var inspection = await storage.InspectSourceAsync(sourcePath);
        var stored = await storage.StoreImmutableAsync(inspection);
        var document = ArchivedDocument.Create(
            DocumentType.Contract,
            inspection.OriginalFileName,
            stored.StoredFileName,
            inspection.MimeType,
            inspection.FileSize,
            inspection.Sha256Hash,
            stored.RelativeStoragePath,
            null,
            null,
            null,
            DateTimeOffset.UtcNow);
        var archivePath = storage.ResolveAbsolutePath(stored.RelativeStoragePath);
        File.SetAttributes(archivePath, File.GetAttributes(archivePath) & ~FileAttributes.ReadOnly);
        await File.WriteAllTextAsync(archivePath, "modified");

        var verification = await storage.VerifyIntegrityAsync(document);

        Assert.Equal(DocumentIntegrityState.Modified, verification.State);
    }

    [Fact]
    public void ResolveAbsolutePath_TraversalOutsideArchive_Throws()
    {
        var storage = new FileSystemDocumentStorage(_archiveDirectory);

        var action = () => storage.ResolveAbsolutePath("../outside.pdf");

        Assert.Throws<InvalidOperationException>(action);
    }

    public void Dispose()
    {
        if (!Directory.Exists(_directory))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(_directory, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(_directory, recursive: true);
    }
}
