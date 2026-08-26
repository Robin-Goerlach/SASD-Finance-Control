using Sasd.FinanceControl.Domain.Validation;
using Xunit;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class IbanValidatorTests
{
    [Theory]
    [InlineData("DE89370400440532013000")]
    [InlineData("DE89 3704 0044 0532 0130 00")]
    [InlineData("GB82WEST12345698765432")]
    public void IsValid_KnownValidIban_ReturnsTrue(string iban)
    {
        Assert.True(IbanValidator.IsValid(iban));
    }

    [Theory]
    [InlineData("DE89370400440532013001")]
    [InlineData("DE00")]
    [InlineData("")]
    public void IsValid_InvalidIban_ReturnsFalse(string iban)
    {
        Assert.False(IbanValidator.IsValid(iban));
    }
}
