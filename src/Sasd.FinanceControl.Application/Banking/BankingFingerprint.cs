using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Sasd.FinanceControl.Application.Banking;

/// <summary>Creates deterministic SHA-256 fingerprints for normalized transaction data.</summary>
internal static class BankingFingerprint
{
    /// <summary>
    /// Creates a stable hash. The occurrence number distinguishes otherwise
    /// identical rows that legitimately occur more than once in one statement.
    /// </summary>
    public static string Create(Guid bankAccountId, ParsedBankTransactionRow row, int occurrence)
    {
        var fields = new[]
        {
            bankAccountId.ToString("D"),
            row.BookingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            row.ValueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty,
            row.Amount.ToString("G29", CultureInfo.InvariantCulture),
            row.CurrencyCode,
            row.Direction,
            row.RawDescription,
            row.CounterpartyName ?? string.Empty,
            row.CounterpartyIban ?? string.Empty,
            row.MandateReference ?? string.Empty,
            row.EndToEndId ?? string.Empty,
            row.BankReference ?? string.Empty,
            row.IsReversal ? "1" : "0",
            occurrence.ToString(CultureInfo.InvariantCulture),
        };

        // Length-prefixing avoids separator ambiguity even when imported source
        // text itself contains arbitrary punctuation or line breaks.
        var builder = new StringBuilder();
        foreach (var field in fields)
        {
            builder.Append(field.Length.ToString(CultureInfo.InvariantCulture));
            builder.Append(':');
            builder.Append(field);
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }

    /// <summary>Creates the occurrence-group key without the occurrence counter.</summary>
    public static string CreateOccurrenceKey(Guid bankAccountId, ParsedBankTransactionRow row)
        => Create(bankAccountId, row, 0);
}
