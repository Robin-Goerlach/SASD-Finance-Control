namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents an imported bank transaction.
/// </summary>
/// <remarks>
/// Imported banking data is deliberately immutable. The bank statement is the
/// system's single point of truth for actual cash movement. Later enrichment
/// such as categories, supplier links, invoice links or notes must therefore be
/// stored separately instead of modifying the imported transaction itself.
/// </remarks>
public sealed class BankTransaction
{
    /// <summary>
    /// Gets the persistence identifier.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Gets the booking date reported by the bank.
    /// </summary>
    public DateOnly BookingDate { get; }

    /// <summary>
    /// Gets the amount exactly as represented by the normalized import.
    /// </summary>
    public decimal Amount { get; }

    /// <summary>
    /// Gets the ISO-style currency code in uppercase form.
    /// </summary>
    public string CurrencyCode { get; }

    /// <summary>
    /// Gets the normalized transaction direction, for example
    /// <c>credit</c> or <c>debit</c>.
    /// </summary>
    public string Direction { get; }

    /// <summary>
    /// Gets the unmodified descriptive text from the source data.
    /// </summary>
    public string RawDescription { get; }

    /// <summary>
    /// Gets a stable hash used by a later import pipeline for duplicate
    /// detection.
    /// </summary>
    public string TransactionHash { get; }

    /// <summary>
    /// Initializes an immutable imported bank transaction.
    /// </summary>
    /// <param name="bookingDate">Bank booking date.</param>
    /// <param name="amount">Transaction amount.</param>
    /// <param name="currencyCode">Currency code.</param>
    /// <param name="direction">Transaction direction.</param>
    /// <param name="rawDescription">Original bank description.</param>
    /// <param name="transactionHash">Stable transaction fingerprint.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when a required textual value is empty or whitespace.
    /// </exception>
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
            throw new ArgumentException("A currency code is required.", nameof(currencyCode));
        }

        if (string.IsNullOrWhiteSpace(direction))
        {
            throw new ArgumentException("A transaction direction is required.", nameof(direction));
        }

        if (string.IsNullOrWhiteSpace(rawDescription))
        {
            throw new ArgumentException("A raw description is required.", nameof(rawDescription));
        }

        if (string.IsNullOrWhiteSpace(transactionHash))
        {
            throw new ArgumentException("A transaction hash is required.", nameof(transactionHash));
        }

        BookingDate = bookingDate;
        Amount = amount;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        Direction = direction.Trim().ToLowerInvariant();
        RawDescription = rawDescription;
        TransactionHash = transactionHash;
    }
}
