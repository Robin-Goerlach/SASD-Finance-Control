namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents one immutable bank-statement import for a configured bank account.
/// </summary>
/// <remarks>
/// A statement records where imported bank transactions came from. Its source
/// file is archived separately and identified by SHA-256. The statement itself
/// is never edited after import; later business enrichments belong to separate
/// modules and relations.
/// </remarks>
public sealed class BankStatement
{
    private BankStatement(
        Guid id,
        Guid bankAccountId,
        string sourceFileName,
        string fileSha256,
        string importSource,
        Guid originalDocumentId,
        DateOnly? periodFrom,
        DateOnly? periodTo,
        string? statementNumber,
        decimal? openingBalance,
        decimal? closingBalance,
        string currencyCode,
        DateTimeOffset importedAtUtc)
    {
        Id = id == Guid.Empty
            ? throw new ArgumentException("A statement id is required.", nameof(id))
            : id;
        BankAccountId = bankAccountId == Guid.Empty
            ? throw new ArgumentException("A bank-account id is required.", nameof(bankAccountId))
            : bankAccountId;
        SourceFileName = NormalizeRequired(sourceFileName, 260, nameof(sourceFileName));
        FileSha256 = NormalizeSha256(fileSha256);
        ImportSource = NormalizeRequired(importSource, 80, nameof(importSource));
        OriginalDocumentId = originalDocumentId == Guid.Empty
            ? throw new ArgumentException("An archived source-document id is required.", nameof(originalDocumentId))
            : originalDocumentId;
        PeriodFrom = periodFrom;
        PeriodTo = periodTo;
        StatementNumber = NormalizeOptional(statementNumber, 100, nameof(statementNumber));
        OpeningBalance = openingBalance;
        ClosingBalance = closingBalance;
        CurrencyCode = NormalizeCurrencyCode(currencyCode);
        ImportedAtUtc = importedAtUtc;

        if (PeriodFrom is not null && PeriodTo is not null && PeriodFrom > PeriodTo)
        {
            throw new ArgumentException("The statement period start must not be after its end.", nameof(periodFrom));
        }
    }

    /// <summary>Gets the stable statement identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets the configured SASD bank account to which the statement belongs.</summary>
    public Guid BankAccountId { get; }

    /// <summary>Gets the original source-file name as supplied by the user.</summary>
    public string SourceFileName { get; }

    /// <summary>Gets the SHA-256 digest of the exact source file.</summary>
    public string FileSha256 { get; }

    /// <summary>Gets a short importer/source label, for example <c>CSV</c>.</summary>
    public string ImportSource { get; }

    /// <summary>Gets the immutable archived document containing the exact source bytes.</summary>
    public Guid OriginalDocumentId { get; }

    /// <summary>Gets the earliest booking date represented by the import, if known.</summary>
    public DateOnly? PeriodFrom { get; }

    /// <summary>Gets the latest booking date represented by the import, if known.</summary>
    public DateOnly? PeriodTo { get; }

    /// <summary>Gets an optional statement number reported by the source.</summary>
    public string? StatementNumber { get; }

    /// <summary>Gets the optional opening balance exactly represented as a .NET decimal.</summary>
    public decimal? OpeningBalance { get; }

    /// <summary>Gets the optional closing balance exactly represented as a .NET decimal.</summary>
    public decimal? ClosingBalance { get; }

    /// <summary>Gets the three-letter statement currency.</summary>
    public string CurrencyCode { get; }

    /// <summary>Gets the UTC timestamp at which the import became persistent.</summary>
    public DateTimeOffset ImportedAtUtc { get; }

    /// <summary>Creates a new immutable statement instance.</summary>
    public static BankStatement Create(
        Guid bankAccountId,
        string sourceFileName,
        string fileSha256,
        string importSource,
        Guid originalDocumentId,
        DateOnly? periodFrom,
        DateOnly? periodTo,
        string? statementNumber,
        decimal? openingBalance,
        decimal? closingBalance,
        string currencyCode,
        DateTimeOffset importedAtUtc)
        => new(
            Guid.NewGuid(),
            bankAccountId,
            sourceFileName,
            fileSha256,
            importSource,
            originalDocumentId,
            periodFrom,
            periodTo,
            statementNumber,
            openingBalance,
            closingBalance,
            currencyCode,
            importedAtUtc);

    /// <summary>Restores a previously persisted immutable statement.</summary>
    public static BankStatement Restore(
        Guid id,
        Guid bankAccountId,
        string sourceFileName,
        string fileSha256,
        string importSource,
        Guid originalDocumentId,
        DateOnly? periodFrom,
        DateOnly? periodTo,
        string? statementNumber,
        decimal? openingBalance,
        decimal? closingBalance,
        string currencyCode,
        DateTimeOffset importedAtUtc)
        => new(
            id,
            bankAccountId,
            sourceFileName,
            fileSha256,
            importSource,
            originalDocumentId,
            periodFrom,
            periodTo,
            statementNumber,
            openingBalance,
            closingBalance,
            currencyCode,
            importedAtUtc);

    private static string NormalizeSha256(string value)
    {
        var normalized = NormalizeRequired(value, 64, nameof(value)).ToUpperInvariant();
        if (normalized.Length != 64 || normalized.Any(character => !Uri.IsHexDigit(character)))
        {
            throw new ArgumentException("A SHA-256 value must contain exactly 64 hexadecimal characters.", nameof(value));
        }

        return normalized;
    }

    private static string NormalizeCurrencyCode(string value)
    {
        var normalized = NormalizeRequired(value, 3, nameof(value)).ToUpperInvariant();
        if (normalized.Length != 3 || normalized.Any(character => !char.IsAsciiLetterUpper(character)))
        {
            throw new ArgumentException("The currency code must contain exactly three letters.", nameof(value));
        }

        return normalized;
    }

    private static string NormalizeRequired(string value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"The value may not exceed {maxLength} characters.", parameterName);
        }

        return normalized;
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
