using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Sasd.FinanceControl.Application.Banking;

namespace Sasd.FinanceControl.Import.Banking;

/// <summary>
/// Conservative CSV banking adapter with delimiter, encoding and common German/
/// English column-name detection.
/// </summary>
/// <remarks>
/// The importer deliberately fails on ambiguous mandatory values instead of
/// silently inventing financial data. The exact source bytes are archived by
/// the Application layer after a successful preview.
/// </remarks>
public sealed class CsvBankStatementFileImporter : IBankStatementFileImporter
{
    private static readonly string[] BookingDateAliases =
    [
        "buchungstag", "buchungsdatum", "buchung", "bookingdate", "bookingday", "date",
    ];

    private static readonly string[] ValueDateAliases =
    [
        "valuta", "valutadatum", "wertstellung", "wertstellungsdatum", "valuedate",
    ];

    private static readonly string[] AmountAliases =
    [
        "betrag", "umsatz", "amount", "transactionamount",
    ];

    private static readonly string[] DebitAmountAliases =
    [
        "soll", "belastung", "debit", "debitamount",
    ];

    private static readonly string[] CreditAmountAliases =
    [
        "haben", "gutschrift", "credit", "creditamount",
    ];

    private static readonly string[] CurrencyAliases =
    [
        "wahrung", "waehrung", "currency", "currencycode",
    ];

    private static readonly string[] DirectionAliases =
    [
        "sollhaben", "sollhabenkennzeichen", "richtung", "direction", "debitcredit", "creditdebit",
    ];

    private static readonly string[] PurposeAliases =
    [
        "verwendungszweck", "zweck", "purpose", "description", "details", "paymentdetails",
    ];

    private static readonly string[] BookingTextAliases =
    [
        "buchungstext", "umsatzart", "umsatztyp", "transactiontype", "bookingtext",
    ];

    private static readonly string[] CounterpartyAliases =
    [
        "begunstigterzahlungspflichtiger", "beguenstigterzahlungspflichtiger",
        "auftraggeberempfanger", "auftraggeberempfaenger", "zahlungspartner",
        "namezahlungsbeteiligter", "gegenpartei", "counterparty", "payee", "payer",
        "zahlungsempfanger", "zahlungsempfaenger", "zahlungspflichtiger",
    ];

    private static readonly string[] CounterpartyIbanAliases =
    [
        "kontonummeriban", "iban", "gegenkontoiban", "ibanzahlungsbeteiligter", "counterpartyiban",
    ];

    private static readonly string[] MandateAliases =
    [
        "mandatsreferenz", "mandat", "mandatereference", "mandateref",
    ];

    private static readonly string[] EndToEndAliases =
    [
        "kundenreferenzendtoend", "endtoend", "endtoendid", "endtoendreferenz", "endtoendreference",
    ];

    private static readonly string[] BankReferenceAliases =
    [
        "bankreferenz", "sammlerreferenz", "kundenreferenz", "referenz", "bankreference", "reference",
    ];

    private static readonly string[] ReversalAliases =
    [
        "storno", "stornokennzeichen", "reversal", "reversalflag", "reversed",
    ];

    /// <inheritdoc />
    public async Task<ParsedBankStatementFile> ParseAsync(
        string sourceFilePath,
        string defaultCurrencyCode,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath))
        {
            throw new ArgumentException("Eine CSV-Datei ist erforderlich.", nameof(sourceFilePath));
        }

        if (!File.Exists(sourceFilePath))
        {
            throw new FileNotFoundException("Die CSV-Datei wurde nicht gefunden.", sourceFilePath);
        }

        var bytes = await File.ReadAllBytesAsync(sourceFilePath, cancellationToken).ConfigureAwait(false);
        if (bytes.Length == 0)
        {
            throw new InvalidDataException("Die CSV-Datei ist leer.");
        }

        var fileSha256 = Convert.ToHexString(SHA256.HashData(bytes));
        var (text, encodingName) = Decode(bytes);
        var delimiter = DetectDelimiter(text);
        var records = ParseRecords(text, delimiter);
        if (records.Count < 2)
        {
            throw new InvalidDataException("Die CSV-Datei enthält keine auswertbaren Buchungszeilen.");
        }

        var headerIndex = FindHeaderIndex(records);
        if (headerIndex < 0)
        {
            throw new InvalidDataException(
                "Es konnte keine CSV-Kopfzeile mit Buchungsdatum und Betrag/Soll/Haben erkannt werden.");
        }

        var headers = records[headerIndex].Select(NormalizeHeader).ToArray();
        var columns = CreateColumnMap(headers);
        var warnings = new List<string>();
        var parsedRows = new List<ParsedBankTransactionRow>();

        for (var recordIndex = headerIndex + 1; recordIndex < records.Count; recordIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var record = records[recordIndex];
            if (record.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            // A footer or metadata row without a booking date is ignored only
            // when it also contains no amount. A partly populated transaction
            // row is treated as an error to protect financial integrity.
            var bookingText = Get(record, columns.BookingDate);
            var hasAmountData = HasAmountData(record, columns);
            if (string.IsNullOrWhiteSpace(bookingText) && !hasAmountData)
            {
                continue;
            }

            var sourceRowNumber = recordIndex + 1;
            var bookingDate = ParseDateRequired(bookingText, sourceRowNumber, "Buchungsdatum");
            var valueDate = ParseDateOptional(Get(record, columns.ValueDate), sourceRowNumber, "Wertstellung");
            var parsedAmount = ParseAmount(record, columns, sourceRowNumber);
            var directionText = Get(record, columns.Direction);
            var direction = ParseDirection(directionText, parsedAmount, warnings);
            var amount = NormalizeAmountSign(parsedAmount, direction, directionText, sourceRowNumber, warnings);
            var currency = ParseCurrency(Get(record, columns.Currency), defaultCurrencyCode, sourceRowNumber);

            var purpose = Get(record, columns.Purpose);
            var bookingType = Get(record, columns.BookingText);
            var rawDescription = BuildDescription(bookingType, purpose);
            if (string.IsNullOrWhiteSpace(rawDescription))
            {
                rawDescription = Get(record, columns.Counterparty);
            }
            if (string.IsNullOrWhiteSpace(rawDescription))
            {
                throw new InvalidDataException($"CSV-Zeile {sourceRowNumber}: Ein Original-/Verwendungszwecktext fehlt.");
            }

            var reversalText = Get(record, columns.Reversal);
            var isReversal = ParseReversal(reversalText, bookingType);

            parsedRows.Add(new ParsedBankTransactionRow(
                sourceRowNumber,
                bookingDate,
                valueDate,
                amount,
                currency,
                direction,
                rawDescription,
                NormalizeOptional(Get(record, columns.Counterparty)),
                NormalizeIbanLike(Get(record, columns.CounterpartyIban)),
                NormalizeOptional(Get(record, columns.MandateReference)),
                NormalizeOptional(Get(record, columns.EndToEndId)),
                NormalizeOptional(Get(record, columns.BankReference)),
                isReversal));
        }

        if (parsedRows.Count == 0)
        {
            throw new InvalidDataException("Die CSV-Datei enthält nach der Kopfzeile keine importierbaren Transaktionen.");
        }

        var distinctCurrencies = parsedRows.Select(row => row.CurrencyCode).Distinct(StringComparer.Ordinal).ToArray();
        if (distinctCurrencies.Length > 1)
        {
            warnings.Add("Die Datei enthält mehrere Währungen. Der Kontoauszug wird mit der Kontowährung gekennzeichnet; jede Transaktion behält ihre eigene Währung.");
        }

        var periodFrom = parsedRows.Min(row => row.BookingDate);
        var periodTo = parsedRows.Max(row => row.BookingDate);
        var metadataRows = records.Take(headerIndex).ToArray();
        var (openingBalance, closingBalance) = TryReadBalances(metadataRows);
        var statementNumber = TryReadStatementNumber(metadataRows);

        return new ParsedBankStatementFile(
            Path.GetFullPath(sourceFilePath),
            Path.GetFileName(sourceFilePath) ?? throw new InvalidDataException("Der Quelldateiname konnte nicht bestimmt werden."),
            fileSha256,
            "CSV",
            encodingName,
            (delimiter switch
            {
                ';' => "Semikolon (;) ",
                ',' => "Komma (,) ",
                '\t' => "Tabulator",
                _ => delimiter.ToString(),
            }).Trim(),
            periodFrom,
            periodTo,
            statementNumber,
            openingBalance,
            closingBalance,
            NormalizeCurrency(defaultCurrencyCode),
            parsedRows,
            warnings.Distinct(StringComparer.Ordinal).ToArray());
    }

    private static CsvColumns CreateColumnMap(IReadOnlyList<string> headers)
    {
        var bookingDate = Find(headers, BookingDateAliases);
        var amount = Find(headers, AmountAliases);
        var debit = Find(headers, DebitAmountAliases);
        var credit = Find(headers, CreditAmountAliases);
        if (bookingDate < 0 || (amount < 0 && debit < 0 && credit < 0))
        {
            throw new InvalidDataException("Pflichtspalten für Buchungsdatum und Betrag wurden nicht erkannt.");
        }

        return new CsvColumns(
            bookingDate,
            Find(headers, ValueDateAliases),
            amount,
            debit,
            credit,
            Find(headers, CurrencyAliases),
            Find(headers, DirectionAliases),
            Find(headers, PurposeAliases),
            Find(headers, BookingTextAliases),
            Find(headers, CounterpartyAliases),
            Find(headers, CounterpartyIbanAliases),
            Find(headers, MandateAliases),
            Find(headers, EndToEndAliases),
            Find(headers, BankReferenceAliases),
            Find(headers, ReversalAliases));
    }

    private static int FindHeaderIndex(IReadOnlyList<List<string>> records)
    {
        var bestIndex = -1;
        var bestScore = -1;
        var limit = Math.Min(records.Count, 25);
        for (var i = 0; i < limit; i++)
        {
            var headers = records[i].Select(NormalizeHeader).ToArray();
            var hasDate = Find(headers, BookingDateAliases) >= 0;
            var hasAmount = Find(headers, AmountAliases) >= 0
                || Find(headers, DebitAmountAliases) >= 0
                || Find(headers, CreditAmountAliases) >= 0;
            if (!hasDate || !hasAmount)
            {
                continue;
            }

            var score = 0;
            foreach (var aliases in new[]
                     {
                         BookingDateAliases, ValueDateAliases, AmountAliases, DebitAmountAliases,
                         CreditAmountAliases, CurrencyAliases, PurposeAliases, BookingTextAliases,
                         CounterpartyAliases, CounterpartyIbanAliases, MandateAliases, EndToEndAliases,
                     })
            {
                if (Find(headers, aliases) >= 0)
                {
                    score++;
                }
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    private static int Find(IReadOnlyList<string> headers, IEnumerable<string> aliases)
    {
        var normalizedAliases = aliases.Select(NormalizeHeader).ToHashSet(StringComparer.Ordinal);
        for (var i = 0; i < headers.Count; i++)
        {
            if (normalizedAliases.Contains(headers[i]))
            {
                return i;
            }
        }

        return -1;
    }

    private static string Get(IReadOnlyList<string> row, int index)
        => index >= 0 && index < row.Count ? row[index] : string.Empty;

    private static bool HasAmountData(IReadOnlyList<string> row, CsvColumns columns)
        => !string.IsNullOrWhiteSpace(Get(row, columns.Amount))
           || !string.IsNullOrWhiteSpace(Get(row, columns.DebitAmount))
           || !string.IsNullOrWhiteSpace(Get(row, columns.CreditAmount));

    private static decimal ParseAmount(IReadOnlyList<string> row, CsvColumns columns, int sourceRowNumber)
    {
        if (columns.Amount >= 0 && !string.IsNullOrWhiteSpace(Get(row, columns.Amount)))
        {
            return ParseDecimal(Get(row, columns.Amount), sourceRowNumber, "Betrag");
        }

        var debit = Get(row, columns.DebitAmount);
        var credit = Get(row, columns.CreditAmount);
        if (!string.IsNullOrWhiteSpace(debit) && !string.IsNullOrWhiteSpace(credit))
        {
            throw new InvalidDataException($"CSV-Zeile {sourceRowNumber}: Soll und Haben sind gleichzeitig befüllt.");
        }

        if (!string.IsNullOrWhiteSpace(debit))
        {
            return -Math.Abs(ParseDecimal(debit, sourceRowNumber, "Soll"));
        }

        if (!string.IsNullOrWhiteSpace(credit))
        {
            return Math.Abs(ParseDecimal(credit, sourceRowNumber, "Haben"));
        }

        throw new InvalidDataException($"CSV-Zeile {sourceRowNumber}: Ein Betrag fehlt.");
    }

    private static decimal ParseDecimal(string value, int row, string field)
    {
        var text = value.Trim()
            .Replace("\u00A0", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("EUR", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("€", string.Empty, StringComparison.Ordinal);

        var negativeParentheses = text.StartsWith('(') && text.EndsWith(')');
        if (negativeParentheses)
        {
            text = text[1..^1];
        }

        var lastComma = text.LastIndexOf(',');
        var lastDot = text.LastIndexOf('.');
        if (lastComma >= 0 && lastDot >= 0)
        {
            var decimalSeparator = lastComma > lastDot ? ',' : '.';
            var thousandsSeparator = decimalSeparator == ',' ? '.' : ',';
            text = text.Replace(thousandsSeparator.ToString(), string.Empty, StringComparison.Ordinal)
                .Replace(decimalSeparator, '.');
        }
        else if (lastComma >= 0 || lastDot >= 0)
        {
            var separator = lastComma >= 0 ? ',' : '.';
            var index = Math.Max(lastComma, lastDot);
            var fractionalDigits = text.Length - index - 1;
            if (fractionalDigits == 3 && index > 0)
            {
                text = text.Replace(separator.ToString(), string.Empty, StringComparison.Ordinal);
            }
            else
            {
                text = text.Replace(separator, '.');
            }
        }

        if (!decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var result))
        {
            throw new InvalidDataException($"CSV-Zeile {row}: {field} '{value}' ist kein eindeutiger Geldbetrag.");
        }

        return negativeParentheses ? -Math.Abs(result) : result;
    }

    private static DateOnly ParseDateRequired(string value, int row, string field)
        => ParseDateOptional(value, row, field)
           ?? throw new InvalidDataException($"CSV-Zeile {row}: {field} fehlt.");

    private static DateOnly? ParseDateOptional(string value, int row, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var formats = new[]
        {
            "dd.MM.yyyy", "d.M.yyyy", "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "MM/dd/yyyy",
        };
        if (DateOnly.TryParseExact(value.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }

        throw new InvalidDataException($"CSV-Zeile {row}: {field} '{value}' hat kein unterstütztes Datumsformat.");
    }

    private static string ParseDirection(string value, decimal amount, ICollection<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return amount < 0m ? "debit" : "credit";
        }

        var normalized = NormalizeHeader(value);
        if (normalized is "debit" or "soll" or "s" or "dr" or "outgoing" or "belastung")
        {
            return "debit";
        }
        if (normalized is "credit" or "haben" or "h" or "cr" or "incoming" or "gutschrift")
        {
            return "credit";
        }

        warnings.Add($"Unbekanntes Soll/Haben-Kennzeichen '{value}' wurde anhand des Betrags interpretiert.");
        return amount < 0m ? "debit" : "credit";
    }

    private static decimal NormalizeAmountSign(
        decimal amount,
        string direction,
        string explicitDirection,
        int sourceRowNumber,
        ICollection<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(explicitDirection) || amount == 0m)
        {
            return amount;
        }

        var normalized = direction == "debit" ? -Math.Abs(amount) : Math.Abs(amount);
        if (normalized != amount)
        {
            // Some bank exports use a positive absolute amount plus a separate
            // Soll/Haben indicator. Preserve both source facts by deriving the
            // signed normalized amount from that explicit indicator and tell the
            // user in the preview that normalization occurred.
            warnings.Add(
                $"CSV-Zeile {sourceRowNumber}: Das Betragsvorzeichen wurde anhand des Soll/Haben-Kennzeichens normalisiert.");
        }

        return normalized;
    }

    private static bool ParseReversal(string explicitValue, string bookingText)
    {
        if (!string.IsNullOrWhiteSpace(explicitValue))
        {
            var normalized = NormalizeHeader(explicitValue);
            if (normalized is "1" or "true" or "ja" or "yes" or "y" or "storno" or "reversal")
            {
                return true;
            }
            if (normalized is "0" or "false" or "nein" or "no" or "n")
            {
                return false;
            }
        }

        var bookingNormalized = NormalizeHeader(bookingText);
        return bookingNormalized.Contains("storno", StringComparison.Ordinal)
               || bookingNormalized.Contains("ruecklastschrift", StringComparison.Ordinal)
               || bookingNormalized.Contains("reversal", StringComparison.Ordinal);
    }

    private static string BuildDescription(string bookingText, string purpose)
    {
        if (string.IsNullOrEmpty(bookingText))
        {
            return purpose;
        }
        if (string.IsNullOrEmpty(purpose))
        {
            return bookingText;
        }

        // Keep the decoded field contents intact; only the explicit separator is
        // introduced so both source columns remain visible to later users.
        return bookingText + " | " + purpose;
    }

    private static string ParseCurrency(string value, string defaultCurrencyCode, int row)
    {
        try
        {
            return NormalizeCurrency(string.IsNullOrWhiteSpace(value) ? defaultCurrencyCode : value);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException($"CSV-Zeile {row}: Die Währung '{value}' ist ungültig.", exception);
        }
    }

    private static string NormalizeCurrency(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A currency is required.", nameof(value));
        }

        var normalized = value.Trim().ToUpperInvariant();
        if (normalized == "€")
        {
            normalized = "EUR";
        }

        if (normalized.Length != 3 || normalized.Any(character => !char.IsAsciiLetterUpper(character)))
        {
            throw new ArgumentException("Currency must contain three letters.", nameof(value));
        }

        return normalized;
    }

    private static string? NormalizeOptional(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeIbanLike(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return new string(value.Where(character => !char.IsWhiteSpace(character)).ToArray()).ToUpperInvariant();
    }

    private static (decimal? OpeningBalance, decimal? ClosingBalance) TryReadBalances(IReadOnlyList<List<string>> metadataRows)
    {
        decimal? opening = null;
        decimal? closing = null;
        for (var i = 0; i < metadataRows.Count; i++)
        {
            var row = metadataRows[i];
            if (row.Count < 2)
            {
                continue;
            }

            var label = NormalizeHeader(row[0]);
            try
            {
                if (label is "anfangssaldo" or "eroffnungssaldo" or "openingbalance")
                {
                    opening = ParseDecimal(row[1], i + 1, "Anfangssaldo");
                }
                else if (label is "endsaldo" or "schlusssaldo" or "closingbalance")
                {
                    closing = ParseDecimal(row[1], i + 1, "Endsaldo");
                }
            }
            catch (InvalidDataException)
            {
                // Metadata is optional. Transaction rows remain strict, while a
                // non-standard balance preamble must not prevent an otherwise
                // trustworthy statement import.
            }
        }

        return (opening, closing);
    }

    private static string? TryReadStatementNumber(IReadOnlyList<List<string>> metadataRows)
    {
        foreach (var row in metadataRows)
        {
            if (row.Count < 2)
            {
                continue;
            }

            var label = NormalizeHeader(row[0]);
            if (label is "kontoauszugsnummer" or "auszugsnummer" or "statementnumber" or "statementno")
            {
                var value = NormalizeOptional(row[1]);
                return value is { Length: > 100 } ? value[..100] : value;
            }
        }

        return null;
    }

    private static (string Text, string EncodingName) Decode(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return (Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3), "UTF-8 BOM");
        }
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return (Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2), "UTF-16 LE");
        }
        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return (Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2), "UTF-16 BE");
        }

        try
        {
            var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            return (strictUtf8.GetString(bytes), "UTF-8");
        }
        catch (DecoderFallbackException)
        {
            // German bank exports are still frequently ISO-8859-1/Windows-1252
            // compatible. Latin-1 is deterministic and handles umlauts without
            // adding a platform-specific code-page dependency.
            var text = Encoding.Latin1.GetString(bytes).Replace('\u0080', '€');
            return (text, "Latin-1 fallback");
        }
    }

    private static char DetectDelimiter(string text)
    {
        var candidates = new[] { ';', ',', '\t' };
        var best = ';';
        var bestMaximum = -1;
        var bestRecordsWithDelimiter = -1;

        foreach (var candidate in candidates)
        {
            var (maximum, recordsWithDelimiter) = MeasureDelimiter(text, candidate, maxRecords: 20);
            if (maximum > bestMaximum ||
                (maximum == bestMaximum && recordsWithDelimiter > bestRecordsWithDelimiter))
            {
                bestMaximum = maximum;
                bestRecordsWithDelimiter = recordsWithDelimiter;
                best = candidate;
            }
        }

        if (bestMaximum <= 0)
        {
            throw new InvalidDataException("CSV-Trennzeichen konnte nicht erkannt werden.");
        }

        return best;
    }

    /// <summary>
    /// Measures unquoted delimiters in the first logical records rather than
    /// looking only at the first line. Several banks prepend metadata such as an
    /// export timestamp before the actual CSV header.
    /// </summary>
    private static (int Maximum, int RecordsWithDelimiter) MeasureDelimiter(
        string text,
        char delimiter,
        int maxRecords)
    {
        var maximum = 0;
        var recordsWithDelimiter = 0;
        var current = 0;
        var records = 0;
        var inQuotes = false;

        for (var i = 0; i < text.Length && records < maxRecords; i++)
        {
            var character = text[i];
            if (character == '"')
            {
                if (inQuotes && i + 1 < text.Length && text[i + 1] == '"')
                {
                    i++;
                    continue;
                }

                inQuotes = !inQuotes;
                continue;
            }

            if (!inQuotes && character == delimiter)
            {
                current++;
                continue;
            }

            if (!inQuotes && (character == '\r' || character == '\n'))
            {
                maximum = Math.Max(maximum, current);
                if (current > 0)
                {
                    recordsWithDelimiter++;
                }

                current = 0;
                records++;
                if (character == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }
            }
        }

        if (records < maxRecords && current > 0)
        {
            maximum = Math.Max(maximum, current);
            recordsWithDelimiter++;
        }

        return (maximum, recordsWithDelimiter);
    }

    private static List<List<string>> ParseRecords(string text, char delimiter)
    {
        var records = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < text.Length; i++)
        {
            var character = text[i];
            if (character == '"')
            {
                if (inQuotes && i + 1 < text.Length && text[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
                continue;
            }

            if (!inQuotes && character == delimiter)
            {
                row.Add(field.ToString());
                field.Clear();
                continue;
            }

            if (!inQuotes && (character == '\r' || character == '\n'))
            {
                if (character == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }

                row.Add(field.ToString());
                field.Clear();
                records.Add(row);
                row = new List<string>();
                continue;
            }

            field.Append(character);
        }

        if (inQuotes)
        {
            throw new InvalidDataException("CSV-Datei enthält ein nicht geschlossenes Anführungszeichen.");
        }

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            records.Add(row);
        }

        return records;
    }

    private static string NormalizeHeader(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var decomposed = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
    }

    private sealed record CsvColumns(
        int BookingDate,
        int ValueDate,
        int Amount,
        int DebitAmount,
        int CreditAmount,
        int Currency,
        int Direction,
        int Purpose,
        int BookingText,
        int Counterparty,
        int CounterpartyIban,
        int MandateReference,
        int EndToEndId,
        int BankReference,
        int Reversal);
}
