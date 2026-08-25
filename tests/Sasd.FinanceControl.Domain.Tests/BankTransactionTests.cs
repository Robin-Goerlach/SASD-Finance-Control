using Xunit;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class BankTransactionTests
{
    [Fact]
    public void Constructor_WithValidValues_NormalizesOnlyDefinedFields()
    {
        // Arrange
        var bookingDate = new DateOnly(2026, 8, 25);
        const string rawDescription = "  Original bank text must stay untouched  ";

        // Act
        var transaction = new BankTransaction(
            bookingDate,
            -42.50m,
            " eur ",
            " DEBIT ",
            rawDescription,
            " hash-123 ");

        // Assert
        Assert.Equal(bookingDate, transaction.BookingDate);
        Assert.Equal(-42.50m, transaction.Amount);
        Assert.Equal("EUR", transaction.CurrencyCode);
        Assert.Equal("debit", transaction.Direction);
        Assert.Equal(rawDescription, transaction.RawDescription);
        Assert.Equal(" hash-123 ", transaction.TransactionHash);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_WithoutTransactionHash_ThrowsArgumentException(string invalidHash)
    {
        var action = () => new BankTransaction(
            new DateOnly(2026, 8, 25),
            10m,
            "EUR",
            "credit",
            "Transfer",
            invalidHash);

        var exception = Assert.Throws<ArgumentException>(action);
        Assert.Equal("transactionHash", exception.ParamName);
    }
}
