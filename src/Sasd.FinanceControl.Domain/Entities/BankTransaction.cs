namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents an immutable imported bank transaction.
/// </summary>
/// <remarks>
/// Imported banking data is deliberately immutable. The bank statement remains
/// the single point of truth for actual cash movement. Later supplier, category,
/// invoice, contract or project assignments must be stored separately instead
/// of changing the values imported here.
/// </remarks>
public sealed class BankTransaction
{
    private BankTransaction(
        int id,
        Guid bankAccountId,
        DateOnly bookingDate,
        DateOnly? valueDate,
        decimal amount,
        string currencyCode,
        string direction,
        string rawDescription,
        string? counterpartyName,
        string? counterpartyIban,
        string? mandateReference,
        string? endToEndId,
        string? bankReference,
        string transactionHash,
        bool isReversal,
        DateTimeOffset importedAtUtc,
        bool requireBankAccount)
    {
        if (id < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), "A transaction id cannot be negative.");
        }

        if (requireBankAccount && bankAccountId == Guid.Empty)
        {
            throw new ArgumentException("A bank-account id is required.", nameof(bankAccountId));
        }

        Id = id;
        BankAccountId = bankAccountId;
        BookingDate = bookingDate;
        ValueDate = valueDate;
        Amount = amount;
        CurrencyCode = NormalizeCurrencyCode(currencyCode);
        Direction = NormalizeDirection(direction);
        RawDescription = ValidateRawDescription(rawDescription);
        CounterpartyName = NormalizeOptional(counterpartyName, 300, nameof(counterpartyName));
        CounterpartyIban = NormalizeOptional(counterpartyIban, 80, nameof(counterpartyIban));
        MandateReference = NormalizeOptional(mandateReference, 200, nameof(mandateReference));
        EndToEndId = NormalizeOptional(endToEndId, 200, nameof(endToEndId));
        BankReference = NormalizeOptional(bankReference, 200, nameof(bankReference));
        TransactionHash = ValidateTransactionHash(transactionHash);
        IsReversal = isReversal;
        ImportedAtUtc = importedAtUtc;
    }

    /// <summary>Gets the persistence identifier. New entities use zero until inserted.</summary>
    public int Id { get; }

    /// <summary>Gets the configured SASD bank account to which the transaction belongs.</summary>
    public Guid BankAccountId { get; }

    /// <summary>Gets the booking date reported by the bank.</summary>
    public DateOnly BookingDate { get; }

    /// <summary>Gets the optional value date reported by the bank.</summary>
    public DateOnly? ValueDate { get; }

    /// <summary>Gets the signed amount exactly as represented by the normalized import.</summary>
    public decimal Amount { get; }

    /// <summary>Gets the three-letter currency code in uppercase form.</summary>
    public string CurrencyCode { get; }

    /// <summary>Gets the canonical direction: <c>debit</c> or <c>credit</c>.</summary>
    public string Direction { get; }

    /// <summary>
    /// Gets the decoded source description without trimming or semantic rewriting.
    /// </summary>
    public string RawDescription { get; }

    /// <summary>Gets the optional counterparty name reported by the bank.</summary>
    public string? CounterpartyName { get; }

    /// <summary>Gets the optional counterparty IBAN/source account reference.</summary>
    public string? CounterpartyIban { get; }

    /// <summary>Gets the optional SEPA mandate reference.</summary>
    public string? MandateReference { get; }

    /// <summary>Gets the optional SEPA end-to-end identifier.</summary>
    public string? EndToEndId { get; }

    /// <summary>Gets an optional bank-provided booking/reference identifier.</summary>
    public string? BankReference { get; }

    /// <summary>Gets the stable SHA-256 fingerprint used for duplicate detection.</summary>
    public string TransactionHash { get; }

    /// <summary>Gets whether the source explicitly marks the booking as a reversal/storno.</summary>
    public bool IsReversal { get; }

    /// <summary>Gets when the transaction was first imported into Finance Control.</summary>
    public DateTimeOffset ImportedAtUtc { get; }

    /// <summary>
    /// Compatibility constructor retained for the Milestone 1 domain contract.
    /// </summary>
    /// <remarks>
    /// Production Banking code should use <see cref="Create"/> because that
    /// requires a bank-account identifier and captures the richer source data.
    /// </remarks>
    public BankTransaction(
        DateOnly bookingDate,
        decimal amount,
        string currencyCode,
        string direction,
        string rawDescription,
        string transactionHash)
        : this(
            0,
            Guid.Empty,
            bookingDate,
            null,
            amount,
            currencyCode,
            direction,
            rawDescription,
            null,
            null,
            null,
            null,
            null,
            transactionHash,
            false,
            DateTimeOffset.UnixEpoch,
            requireBankAccount: false)
    {
    }

    /// <summary>Creates a new immutable imported transaction.</summary>
    public static BankTransaction Create(
        Guid bankAccountId,
        DateOnly bookingDate,
        DateOnly? valueDate,
        decimal amount,
        string currencyCode,
        string direction,
        string rawDescription,
        string? counterpartyName,
        string? counterpartyIban,
        string? mandateReference,
        string? endToEndId,
        string? bankReference,
        string transactionHash,
        bool isReversal,
        DateTimeOffset importedAtUtc)
        => new(
            0,
            bankAccountId,
            bookingDate,
            valueDate,
            amount,
            currencyCode,
            direction,
            rawDescription,
            counterpartyName,
            counterpartyIban,
            mandateReference,
            endToEndId,
            bankReference,
            transactionHash,
            isReversal,
            importedAtUtc,
            requireBankAccount: true);

    /// <summary>Restores a transaction previously persisted by the Banking repository.</summary>
    public static BankTransaction Restore(
        int id,
        Guid bankAccountId,
        DateOnly bookingDate,
        DateOnly? valueDate,
        decimal amount,
        string currencyCode,
        string direction,
        string rawDescription,
        string? counterpartyName,
        string? counterpartyIban,
        string? mandateReference,
        string? endToEndId,
        string? bankReference,
        string transactionHash,
        bool isReversal,
        DateTimeOffset importedAtUtc)
        => new(
            id,
            bankAccountId,
            bookingDate,
            valueDate,
            amount,
            currencyCode,
            direction,
            rawDescription,
            counterpartyName,
            counterpartyIban,
            mandateReference,
            endToEndId,
            bankReference,
            transactionHash,
            isReversal,
            importedAtUtc,
            requireBankAccount: true);

    private static string NormalizeCurrencyCode(string currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
        {
            throw new ArgumentException("A currency code is required.", nameof(currencyCode));
        }

        var normalized = currencyCode.Trim().ToUpperInvariant();
        if (normalized.Length != 3 || normalized.Any(character => !char.IsAsciiLetterUpper(character)))
        {
            throw new ArgumentException("The currency code must contain exactly three letters.", nameof(currencyCode));
        }

        return normalized;
    }

    private static string NormalizeDirection(string direction)
    {
        if (string.IsNullOrWhiteSpace(direction))
        {
            throw new ArgumentException("A transaction direction is required.", nameof(direction));
        }

        var normalized = direction.Trim().ToLowerInvariant();
        if (normalized is not ("debit" or "credit"))
        {
            throw new ArgumentException("Direction must be either 'debit' or 'credit'.", nameof(direction));
        }

        return normalized;
    }

    private static string ValidateRawDescription(string rawDescription)
    {
        if (string.IsNullOrWhiteSpace(rawDescription))
        {
            throw new ArgumentException("A raw description is required.", nameof(rawDescription));
        }

        if (rawDescription.Length > 8000)
        {
            throw new ArgumentException("The raw description may not exceed 8000 characters.", nameof(rawDescription));
        }

        // Deliberately do not Trim(): this field is an imported source value.
        return rawDescription;
    }

    private static string ValidateTransactionHash(string transactionHash)
    {
        if (string.IsNullOrWhiteSpace(transactionHash))
        {
            throw new ArgumentException("A transaction hash is required.", nameof(transactionHash));
        }

        // Compatibility with the Milestone 1 constructor intentionally keeps
        // the caller-provided string untouched. Production fingerprints are
        // generated as canonical 64-character SHA-256 hex values.
        return transactionHash;
    }

    private static string? NormalizeOptional(string? value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"The value may not exceed {maxLength} characters.", parameterName);
        }

        return normalized;
    }
}
