using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class PaymentAssignmentTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 26, 11, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ResolvedWithoutClassification_Throws()
    {
        var action = () => PaymentAssignment.Create(
            42,
            null,
            null,
            PaymentResolutionStatus.Resolved,
            null,
            Now);

        Assert.Throws<ArgumentException>(action);
    }

    [Fact]
    public void Create_IgnoredWithSupplier_Throws()
    {
        var action = () => PaymentAssignment.Create(
            42,
            Guid.NewGuid(),
            null,
            PaymentResolutionStatus.Ignored,
            null,
            Now);

        Assert.Throws<ArgumentException>(action);
    }

    [Fact]
    public void Create_UnresolvedMayContainPartialClassificationAndNormalizesNote()
    {
        var supplierId = Guid.NewGuid();

        var assignment = PaymentAssignment.Create(
            42,
            supplierId,
            null,
            PaymentResolutionStatus.Unresolved,
            "  Rückfrage beim Lieferanten läuft.  ",
            Now);

        Assert.Equal(supplierId, assignment.SupplierId);
        Assert.Null(assignment.CategoryId);
        Assert.Equal(PaymentResolutionStatus.Unresolved, assignment.ResolutionStatus);
        Assert.Equal("Rückfrage beim Lieferanten läuft.", assignment.Note);
    }

    [Fact]
    public void Update_PreservesTransactionAndCreationTimestamp()
    {
        var assignment = PaymentAssignment.Create(
            7,
            null,
            null,
            PaymentResolutionStatus.Unresolved,
            null,
            Now);
        var categoryId = Guid.NewGuid();
        var later = Now.AddMinutes(10);

        assignment.Update(
            null,
            categoryId,
            PaymentResolutionStatus.Resolved,
            "geprüft",
            later);

        Assert.Equal(7, assignment.BankTransactionId);
        Assert.Equal(Now, assignment.CreatedAtUtc);
        Assert.Equal(later, assignment.UpdatedAtUtc);
        Assert.Equal(categoryId, assignment.CategoryId);
        Assert.Equal(PaymentResolutionStatus.Resolved, assignment.ResolutionStatus);
    }
}
