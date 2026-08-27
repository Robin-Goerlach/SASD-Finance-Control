using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class ReconciliationDomainTests
{
    [Fact]
    public void FinanceProject_Create_RejectsEndBeforeStart()
    {
        Assert.Throws<ArgumentException>(() => FinanceProject.Create(
            "PRJ-000001",
            "Finance Control",
            null,
            new DateOnly(2026, 8, 1),
            new DateOnly(2026, 7, 31)));
    }

    [Fact]
    public void CostCenter_Create_NormalizesCode()
    {
        var costCenter = CostCenter.Create(" it-ops ", "IT Operations", null);

        Assert.Equal("IT-OPS", costCenter.Code);
        Assert.True(costCenter.IsActive);
    }

    [Fact]
    public void InvoicePaymentAllocation_Void_PreservesIdentityAndAmount()
    {
        var created = new DateTimeOffset(2026, 8, 26, 10, 0, 0, TimeSpan.Zero);
        var allocation = InvoicePaymentAllocation.Create(Guid.NewGuid(), 42, 125.50m, "Teilzahlung", created);

        allocation.Void(created.AddHours(1), "Falsche Rechnung ausgewählt");

        Assert.True(allocation.IsVoided);
        Assert.Equal(125.50m, allocation.Amount);
        Assert.Equal(42, allocation.BankTransactionId);
        Assert.Equal("Falsche Rechnung ausgewählt", allocation.VoidReason);
    }

    [Fact]
    public void InvoiceLineCostAllocation_RequiresProjectOrCostCenter()
    {
        Assert.Throws<ArgumentException>(() => InvoiceLineCostAllocation.Create(
            Guid.NewGuid(),
            null,
            null,
            10m,
            null,
            DateTimeOffset.UtcNow));
    }

    [Fact]
    public void ContractPaymentMatch_Void_RequiresReason()
    {
        var match = ContractPaymentMatch.Create(Guid.NewGuid(), 7, null, DateTimeOffset.UtcNow);

        Assert.Throws<ArgumentException>(() => match.Void(DateTimeOffset.UtcNow, "  "));
    }
}
