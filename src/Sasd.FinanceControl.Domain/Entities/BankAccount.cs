using Sasd.FinanceControl.Domain.Validation;

namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents bank-account master data used to identify statement sources.
/// </summary>
/// <remarks>
/// The entity contains identification data only. Online-banking credentials,
/// PINs, TANs, API secrets and similar authentication material must never be
/// stored in this aggregate.
/// </remarks>
public sealed class BankAccount
{
    private BankAccount(
        Guid id,
        string displayName,
        string bankName,
        string accountHolder,
        string iban,
        string? bic,
        string currencyCode,
        string? notes,
        bool isActive)
    {
        Id = id == Guid.Empty ? throw new ArgumentException("A bank-account id is required.", nameof(id)) : id;
        DisplayName = NormalizeRequired(displayName, 120, nameof(displayName));
        BankName = NormalizeRequired(bankName, 160, nameof(bankName));
        AccountHolder = NormalizeRequired(accountHolder, 160, nameof(accountHolder));
        Iban = NormalizeIban(iban);
        Bic = NormalizeBic(bic);
        CurrencyCode = NormalizeCurrencyCode(currencyCode);
        Notes = NormalizeOptional(notes, 2000, nameof(notes));
        IsActive = isActive;
    }

    /// <summary>Gets the stable technical identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets the local display label, e.g. "Geschäftskonto".</summary>
    public string DisplayName { get; private set; }

    /// <summary>Gets the bank/institution name.</summary>
    public string BankName { get; private set; }

    /// <summary>Gets the account-holder name.</summary>
    public string AccountHolder { get; private set; }

    /// <summary>Gets the normalized IBAN without spaces.</summary>
    public string Iban { get; private set; }

    /// <summary>Gets the optional normalized BIC.</summary>
    public string? Bic { get; private set; }

    /// <summary>Gets the uppercase three-letter currency code.</summary>
    public string CurrencyCode { get; private set; }

    /// <summary>Gets internal notes that must not contain credentials.</summary>
    public string? Notes { get; private set; }

    /// <summary>Gets whether the account is currently active.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Creates new bank-account master data.</summary>
    public static BankAccount Create(
        string displayName,
        string bankName,
        string accountHolder,
        string iban,
        string? bic,
        string currencyCode,
        string? notes = null)
        => new(Guid.NewGuid(), displayName, bankName, accountHolder, iban, bic, currencyCode, notes, isActive: true);

    /// <summary>Restores bank-account master data from persistence.</summary>
    public static BankAccount Restore(
        Guid id,
        string displayName,
        string bankName,
        string accountHolder,
        string iban,
        string? bic,
        string currencyCode,
        string? notes,
        bool isActive)
        => new(id, displayName, bankName, accountHolder, iban, bic, currencyCode, notes, isActive);

    /// <summary>Updates editable bank-account master data.</summary>
    public void Update(
        string displayName,
        string bankName,
        string accountHolder,
        string iban,
        string? bic,
        string currencyCode,
        string? notes)
    {
        DisplayName = NormalizeRequired(displayName, 120, nameof(displayName));
        BankName = NormalizeRequired(bankName, 160, nameof(bankName));
        AccountHolder = NormalizeRequired(accountHolder, 160, nameof(accountHolder));
        Iban = NormalizeIban(iban);
        Bic = NormalizeBic(bic);
        CurrencyCode = NormalizeCurrencyCode(currencyCode);
        Notes = NormalizeOptional(notes, 2000, nameof(notes));
    }

    /// <summary>Marks the account inactive without deleting financial history.</summary>
    public void Deactivate() => IsActive = false;

    /// <summary>Reactivates an account.</summary>
    public void Activate() => IsActive = true;

    private static string NormalizeIban(string iban)
    {
        if (!IbanValidator.IsValid(iban))
        {
            throw new ArgumentException("The IBAN is not valid.", nameof(iban));
        }

        return IbanValidator.Normalize(iban);
    }

    private static string? NormalizeBic(string? bic)
    {
        if (string.IsNullOrWhiteSpace(bic))
        {
            return null;
        }

        if (!BicValidator.IsValid(bic))
        {
            throw new ArgumentException("The BIC is not valid.", nameof(bic));
        }

        return BicValidator.Normalize(bic);
    }

    private static string NormalizeCurrencyCode(string currencyCode)
    {
        var normalized = NormalizeRequired(currencyCode, 3, nameof(currencyCode)).ToUpperInvariant();
        if (normalized.Length != 3 || normalized.Any(character => !char.IsAsciiLetterUpper(character)))
        {
            throw new ArgumentException("The currency code must contain exactly three letters.", nameof(currencyCode));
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
