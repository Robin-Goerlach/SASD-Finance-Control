namespace Sasd.FinanceControl.Domain.Validation;

/// <summary>
/// Validates and normalizes International Bank Account Numbers (IBANs).
/// </summary>
/// <remarks>
/// The validator implements the ISO 13616 MOD-97 check without converting the
/// complete IBAN into a large integer. This keeps the implementation simple,
/// deterministic and independent from third-party validation libraries.
/// </remarks>
public static class IbanValidator
{
    /// <summary>
    /// Removes spaces and converts the IBAN to uppercase invariant form.
    /// </summary>
    /// <param name="iban">Raw IBAN text.</param>
    /// <returns>Normalized IBAN text.</returns>
    public static string Normalize(string iban)
    {
        ArgumentNullException.ThrowIfNull(iban);
        return new string(iban.Where(character => !char.IsWhiteSpace(character)).ToArray())
            .ToUpperInvariant();
    }

    /// <summary>
    /// Determines whether an IBAN has a structurally valid MOD-97 checksum.
    /// </summary>
    /// <param name="iban">IBAN in raw or normalized form.</param>
    /// <returns><see langword="true"/> when the checksum is valid.</returns>
    public static bool IsValid(string? iban)
    {
        if (string.IsNullOrWhiteSpace(iban))
        {
            return false;
        }

        var normalized = Normalize(iban);

        // ISO 13616 allows at most 34 characters. A valid IBAN contains at
        // least a two-letter country code, two check digits and account data.
        if (normalized.Length is < 15 or > 34)
        {
            return false;
        }

        if (!char.IsAsciiLetterUpper(normalized[0]) ||
            !char.IsAsciiLetterUpper(normalized[1]) ||
            !char.IsAsciiDigit(normalized[2]) ||
            !char.IsAsciiDigit(normalized[3]) ||
            normalized.Any(character => !char.IsAsciiLetterOrDigit(character)))
        {
            return false;
        }

        var remainder = 0;
        var rearranged = normalized[4..] + normalized[..4];

        foreach (var character in rearranged)
        {
            if (char.IsAsciiDigit(character))
            {
                remainder = ((remainder * 10) + (character - '0')) % 97;
                continue;
            }

            // A=10 ... Z=35. Process the two decimal digits one by one to
            // avoid constructing a potentially very large integer.
            var value = character - 'A' + 10;
            remainder = ((remainder * 10) + (value / 10)) % 97;
            remainder = ((remainder * 10) + (value % 10)) % 97;
        }

        return remainder == 1;
    }
}
