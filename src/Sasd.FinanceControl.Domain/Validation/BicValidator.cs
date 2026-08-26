namespace Sasd.FinanceControl.Domain.Validation;

/// <summary>
/// Provides lightweight structural validation for BIC/SWIFT codes.
/// </summary>
public static class BicValidator
{
    /// <summary>
    /// Normalizes a BIC by trimming whitespace and converting to uppercase.
    /// </summary>
    public static string Normalize(string bic)
    {
        ArgumentNullException.ThrowIfNull(bic);
        return bic.Trim().ToUpperInvariant();
    }

    /// <summary>
    /// Checks the ISO 9362 shape of an 8- or 11-character BIC.
    /// </summary>
    public static bool IsValid(string? bic)
    {
        if (string.IsNullOrWhiteSpace(bic))
        {
            return false;
        }

        var normalized = Normalize(bic);
        if (normalized.Length is not (8 or 11))
        {
            return false;
        }

        // BBBBCCLLbbb: bank 4 letters, country 2 letters, location 2
        // alphanumeric characters, optional branch 3 alphanumeric chars.
        return normalized.Take(4).All(char.IsAsciiLetterUpper) &&
               normalized.Skip(4).Take(2).All(char.IsAsciiLetterUpper) &&
               normalized.Skip(6).All(char.IsAsciiLetterOrDigit);
    }
}
