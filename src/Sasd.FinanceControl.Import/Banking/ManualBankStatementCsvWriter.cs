using System.Globalization;
using System.Text;
using Sasd.FinanceControl.Application.Banking;

namespace Sasd.FinanceControl.Import.Banking;

/// <summary>
/// Writes a canonical CSV snapshot for a manually entered bank statement.
/// </summary>
/// <remarks>
/// The temporary file is not the bank's original document. It is an audit
/// artifact containing exactly what the user finalized in Finance Control. The
/// Application layer archives those bytes via Milestone 3 before this staging
/// copy is removed.
/// </remarks>
public sealed class ManualBankStatementCsvWriter : IManualBankStatementSourceWriter
{
    /// <inheritdoc />
    public async Task<string> WriteAsync(
        ManualBankStatementRequest request,
        string currencyCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var root = Path.Combine(
            Path.GetTempPath(),
            "SASD.FinanceControl",
            "manual-bank-statements",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        var label = string.IsNullOrWhiteSpace(request.StatementNumber)
            ? $"{request.PeriodFrom:yyyy-MM-dd}_{request.PeriodTo:yyyy-MM-dd}"
            : SanitizeFileNamePart(request.StatementNumber);
        var filePath = Path.Combine(root, $"Manueller-Kontoauszug-{label}.csv");

        try
        {
            var builder = new StringBuilder();
            builder.AppendLine("SASD Finance Control;Manuell erfasster Kontoauszug");
            if (!string.IsNullOrWhiteSpace(request.StatementNumber))
            {
                AppendRow(builder, "Kontoauszugsnummer", request.StatementNumber.Trim());
            }
            AppendRow(builder, "Zeitraum von", request.PeriodFrom.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));
            AppendRow(builder, "Zeitraum bis", request.PeriodTo.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));
            if (request.OpeningBalance is decimal opening)
            {
                AppendRow(builder, "Anfangssaldo", opening.ToString("G29", CultureInfo.InvariantCulture));
            }
            if (request.ClosingBalance is decimal closing)
            {
                AppendRow(builder, "Endsaldo", closing.ToString("G29", CultureInfo.InvariantCulture));
            }

            AppendRow(
                builder,
            "Buchungstag",
            "Wertstellung",
            "Betrag",
            "Währung",
            "Soll/Haben",
            "Verwendungszweck",
            "Zahlungspartner",
            "Gegenkonto IBAN",
            "Mandatsreferenz",
            "End-to-End-ID",
            "Bankreferenz",
            "Storno");

            foreach (var transaction in request.Transactions)
            {
                cancellationToken.ThrowIfCancellationRequested();
                AppendRow(
                    builder,
                transaction.BookingDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                transaction.ValueDate?.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) ?? string.Empty,
                transaction.Amount.ToString("G29", CultureInfo.InvariantCulture),
                currencyCode,
                transaction.Direction.Equals("debit", StringComparison.OrdinalIgnoreCase) ? "Soll" : "Haben",
                transaction.RawDescription,
                transaction.CounterpartyName ?? string.Empty,
                transaction.CounterpartyIban ?? string.Empty,
                transaction.MandateReference ?? string.Empty,
                transaction.EndToEndId ?? string.Empty,
                transaction.BankReference ?? string.Empty,
                    transaction.IsReversal ? "Ja" : string.Empty);
            }

            await File.WriteAllTextAsync(
                filePath,
                builder.ToString(),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                cancellationToken).ConfigureAwait(false);
            return filePath;
        }
        catch
        {
            // The caller cannot clean up when writing fails before a path is
            // returned. The writer therefore owns rollback of its staging root.
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
            throw;
        }
    }

    /// <inheritdoc />
    public Task DeleteAsync(string filePath, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return Task.CompletedTask;
        }

        try
        {
            var fullPath = Path.GetFullPath(filePath);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (IOException)
        {
            // Staging cleanup is best-effort. The archived evidence file is
            // already authoritative and a temporary-file lock must not turn a
            // successful financial import into an apparent failure.
        }
        catch (UnauthorizedAccessException)
        {
            // See comment above. A later OS temp cleanup can remove the file.
        }

        return Task.CompletedTask;
    }

    private static void AppendRow(StringBuilder builder, params string[] values)
    {
        for (var index = 0; index < values.Length; index++)
        {
            if (index > 0)
            {
                builder.Append(';');
            }

            builder.Append(Escape(values[index]));
        }
        builder.AppendLine();
    }

    private static string Escape(string value)
    {
        var normalized = value.Replace("\r\n", " ", StringComparison.Ordinal)
            .Replace('\r', ' ')
            .Replace('\n', ' ');
        if (normalized.IndexOfAny([';', '"']) < 0)
        {
            return normalized;
        }

        return '"' + normalized.Replace("\"", "\"\"", StringComparison.Ordinal) + '"';
    }

    private static string SanitizeFileNamePart(string value)
    {
        var invalid = Path.GetInvalidFileNameChars().ToHashSet();
        var chars = value.Trim()
            .Select(character => invalid.Contains(character) || char.IsControl(character) ? '_' : character)
            .ToArray();
        var result = new string(chars).Trim();
        if (result.Length == 0)
        {
            return "ohne-nummer";
        }

        return result.Length <= 80 ? result : result[..80];
    }
}
