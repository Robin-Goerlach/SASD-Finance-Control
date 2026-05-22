namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents one immutable bank transaction imported from a bank statement.
/// Fachliche Anreicherungen werden später separat gespeichert.
/// </summary>
public sealed class BankTransaction
{
    public int Id { get; init; }

    public DateOnly BookingDate { get; }

    public decimal Amount { get; }

    public string CurrencyCode { get; }

    public string Direction { get; }

    public string RawDescription { get; }

    public string TransactionHash { get; }

    public BankTransaction(
        DateOnly bookingDate,
        decimal amount,
        string currencyCode,
        string direction,
        string rawDescription,
        string transactionHash)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
        {
            throw new ArgumentException("Currency code must not be empty.", nameof(currencyCode));
        }

        if (string.IsNullOrWhiteSpace(direction))
        {
            throw new ArgumentException("Direction must not be empty.", nameof(direction));
        }

        if (string.IsNullOrWhiteSpace(rawDescription))
        {
            throw new ArgumentException("Raw description must not be empty.", nameof(rawDescription));
        }

        if (string.IsNullOrWhiteSpace(transactionHash))
        {
            throw new ArgumentException("Transaction hash must not be empty.", nameof(transactionHash));
        }

        BookingDate = bookingDate;
        Amount = amount;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        Direction = direction.Trim().ToLowerInvariant();
        RawDescription = rawDescription;
        TransactionHash = transactionHash;
    }
}
