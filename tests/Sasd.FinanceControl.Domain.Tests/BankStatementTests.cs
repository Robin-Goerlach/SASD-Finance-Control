using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class BankStatementTests
{
    [Fact]
    public void Create_WithValidSource_NormalizesHashAndCurrency()
    {
        var statement = BankStatement.Create(
            Guid.NewGuid(), "statement.csv", new string('a', 64), "CSV", Guid.NewGuid(),
            new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 31), null, 100m, 125m, " eur ", DateTimeOffset.UtcNow);

        Assert.Equal(new string('A', 64), statement.FileSha256);
        Assert.Equal("EUR", statement.CurrencyCode);
    }

    [Fact]
    public void Create_WithReversedPeriod_Throws()
    {
        var action = () => BankStatement.Create(
            Guid.NewGuid(), "statement.csv", new string('A', 64), "CSV", Guid.NewGuid(),
            new DateOnly(2026, 8, 31), new DateOnly(2026, 8, 1), null, null, null, "EUR", DateTimeOffset.UtcNow);

        Assert.Throws<ArgumentException>(action);
    }
}
