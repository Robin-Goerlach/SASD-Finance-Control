using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class DocumentLinkTests
{
    [Fact]
    public void Create_StoresStableTargetIdentity()
    {
        var documentId = Guid.NewGuid();
        var supplierId = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 8, 26, 5, 10, 0, TimeSpan.Zero);

        var link = DocumentLink.Create(documentId, DocumentLinkTargetType.Supplier, supplierId, now);

        Assert.NotEqual(Guid.Empty, link.Id);
        Assert.Equal(documentId, link.DocumentId);
        Assert.Equal(DocumentLinkTargetType.Supplier, link.TargetType);
        Assert.Equal(supplierId, link.TargetId);
        Assert.Equal(now, link.CreatedAtUtc);
    }
}
