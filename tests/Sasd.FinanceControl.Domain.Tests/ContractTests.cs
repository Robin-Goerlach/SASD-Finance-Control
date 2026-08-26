using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class ContractTests
{
    [Fact]
    public void Create_MonthlyScheduleFromMonthEnd_KeepsAnchorWithoutDateDrift()
    {
        var contract = CreateContract(
            firstPaymentDate: new DateOnly(2028, 1, 31),
            frequency: ContractPaymentFrequency.Monthly,
            amount: 99.90m);

        var projection = contract.CalculateExpectedPayments(
            new DateOnly(2028, 1, 1),
            new DateOnly(2028, 3, 31));

        Assert.Collection(
            projection,
            item => Assert.Equal(new DateOnly(2028, 1, 31), item.DueDate),
            item => Assert.Equal(new DateOnly(2028, 2, 29), item.DueDate),
            item => Assert.Equal(new DateOnly(2028, 3, 31), item.DueDate));
        Assert.All(projection, item => Assert.Equal(99.90m, item.Amount));
    }

    [Fact]
    public void Create_AutoRenewalWithoutRenewalPeriod_Throws()
    {
        var action = () => Contract.Create(
            "CON-000001",
            Guid.NewGuid(),
            "Managed Server",
            "Hosting",
            null,
            ContractStatus.Active,
            new DateOnly(2026, 1, 1),
            null,
            null,
            30,
            autoRenewal: true,
            renewalPeriodMonths: null,
            50m,
            "EUR",
            ContractPaymentFrequency.Monthly,
            new DateOnly(2026, 1, 1),
            null);

        Assert.Throws<ArgumentOutOfRangeException>(action);
    }

    [Fact]
    public void Create_FrequencyNoneWithAmount_Throws()
    {
        var action = () => Contract.Create(
            "CON-000001",
            Guid.NewGuid(),
            "Framework Agreement",
            "Service",
            null,
            ContractStatus.Active,
            new DateOnly(2026, 1, 1),
            null,
            null,
            null,
            false,
            null,
            20m,
            "EUR",
            ContractPaymentFrequency.None,
            null,
            null);

        Assert.Throws<ArgumentException>(action);
    }

    [Fact]
    public void CalculateExpectedPayments_EndDateCapsProjection()
    {
        var contract = Contract.Create(
            "CON-000001",
            Guid.NewGuid(),
            "Subscription",
            "Software",
            null,
            ContractStatus.NoticeGiven,
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 3, 31),
            null,
            null,
            false,
            null,
            10m,
            "EUR",
            ContractPaymentFrequency.Monthly,
            new DateOnly(2026, 1, 15),
            null);

        var projection = contract.CalculateExpectedPayments(
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31));

        Assert.Equal(3, projection.Count);
        Assert.Equal(new DateOnly(2026, 3, 15), projection[^1].DueDate);
    }

    private static Contract CreateContract(
        DateOnly firstPaymentDate,
        ContractPaymentFrequency frequency,
        decimal amount)
        => Contract.Create(
            "CON-000001",
            Guid.NewGuid(),
            "Example Contract",
            "Service",
            null,
            ContractStatus.Active,
            new DateOnly(2026, 1, 1),
            null,
            null,
            30,
            false,
            null,
            amount,
            "EUR",
            frequency,
            firstPaymentDate,
            null);
}
