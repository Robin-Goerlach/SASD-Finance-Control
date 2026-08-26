using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class ArchivedDocumentTests
{
    [Fact]
    public void Create_NormalizesHashAndProtectsImmutableFileIdentity()
    {
        var importedAt = new DateTimeOffset(2026, 8, 26, 5, 0, 0, TimeSpan.Zero);
        var document = ArchivedDocument.Create(
            DocumentType.Invoice,
            "invoice-4711.pdf",
            new string('A', 64) + ".pdf",
            "application/pdf",
            1234,
            new string('A', 64),
            $"aa/aa/{new string('A', 64)}.pdf",
            new DateOnly(2026, 8, 20),
            "Supplier portal",
            "Original invoice",
            importedAt);

        Assert.NotEqual(Guid.Empty, document.Id);
        Assert.Equal(new string('a', 64), document.Sha256Hash);
        Assert.True(document.IsImmutable);
        Assert.Equal(1234, document.FileSize);
        Assert.Equal(importedAt, document.ImportedAtUtc);
    }

    [Fact]
    public void UpdateMetadata_DoesNotChangeContentIdentity()
    {
        var document = CreateDocument();
        var hash = document.Sha256Hash;
        var path = document.RelativeStoragePath;
        var fileName = document.StoredFileName;

        document.UpdateMetadata(
            DocumentType.Contract,
            new DateOnly(2026, 8, 21),
            "E-Mail",
            "Corrected metadata");

        Assert.Equal(DocumentType.Contract, document.DocumentType);
        Assert.Equal(hash, document.Sha256Hash);
        Assert.Equal(path, document.RelativeStoragePath);
        Assert.Equal(fileName, document.StoredFileName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234")]
    [InlineData("zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz")]
    public void Restore_InvalidSha256_ThrowsArgumentException(string hash)
    {
        var action = () => ArchivedDocument.Restore(
            Guid.NewGuid(),
            DocumentType.Other,
            "file.bin",
            "stored.bin",
            "application/octet-stream",
            1,
            hash,
            "aa/bb/stored.bin",
            null,
            null,
            null,
            true,
            DateTimeOffset.UtcNow);

        Assert.Throws<ArgumentException>(action);
    }

    private static ArchivedDocument CreateDocument()
        => ArchivedDocument.Create(
            DocumentType.Invoice,
            "invoice.pdf",
            new string('b', 64) + ".pdf",
            "application/pdf",
            100,
            new string('b', 64),
            $"bb/bb/{new string('b', 64)}.pdf",
            null,
            null,
            null,
            DateTimeOffset.UtcNow);
}
