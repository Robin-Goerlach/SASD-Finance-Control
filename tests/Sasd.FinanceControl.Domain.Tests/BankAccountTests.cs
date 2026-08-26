using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class BankAccountTests
{
    [Fact]
    public void Create_WithValidIbanAndBic_NormalizesValues()
    {
        var account = BankAccount.Create(
            " Geschäftskonto ",
            " Example Bank ",
            " SASD GmbH ",
            "DE89 3704 0044 0532 0130 00",
            "cobadeffxxx",
            " eur ");

        Assert.Equal("Geschäftskonto", account.DisplayName);
        Assert.Equal("DE89370400440532013000", account.Iban);
        Assert.Equal("COBADEFFXXX", account.Bic);
        Assert.Equal("EUR", account.CurrencyCode);
        Assert.True(account.IsActive);
    }

    [Fact]
    public void Create_WithInvalidIban_ThrowsArgumentException()
    {
        var action = () => BankAccount.Create(
            "Geschäftskonto",
            "Example Bank",
            "SASD GmbH",
            "DE001234",
            null,
            "EUR");

        var exception = Assert.Throws<ArgumentException>(action);
        Assert.Equal("iban", exception.ParamName);
    }
}
