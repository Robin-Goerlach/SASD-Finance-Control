using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Sasd.FinanceControl.Application.Invoices;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Import.Invoices;

/// <summary>
/// Conservative CSV adapter for importing invoice line items.
/// </summary>
/// <remarks>
/// <para>
/// The adapter accepts common German and English column names, quoted fields,
/// UTF encodings with a BOM and either semicolon, comma or tab separators.
/// Financial values are normalized explicitly instead of depending on the
/// Windows process culture.
/// </para>
/// <para>
/// A malformed data row is reported with its source line and makes the entire
/// preview non-importable. The caller therefore never has to guess whether a
/// partially imported supplier invoice is complete.
/// </para>
/// </remarks>
public sealed class CsvInvoiceLineFileImporter : IInvoiceLineFileImporter
{
    private static readonly string[] DescriptionAliases =
    [
        "beschreibung", "positionsbeschreibung", "positionstext", "artikel",
        "artikelbezeichnung", "leistung", "text", "description", "item",
        "itemdescription", "product", "productdescription",
    ];

    private static readonly string[] QuantityAliases =
    [
        "menge", "anzahl", "quantity", "qty",
    ];

    private static readonly string[] UnitAliases =
    [
        "einheit", "mengeneinheit", "unit", "uom",
    ];

    private static readonly string[] UnitPriceAliases =
    [
        "einzelpreisnetto", "nettoeinzelpreis", "nettopreis", "preisnetto",
        "einheitspreisnetto", "unitpricenet", "netunitprice", "unitprice",
        "price",
    ];

    private static readonly string[] TaxRateAliases =
    [
        "ust", "ustsatz", "ustprozent", "mwst", "mwstsatz", "mwstprozent",
        "steuersatz", "steuerprozent", "tax", "taxrate", "vatrate", "vat",
    ];

    /// <inheritdoc />
    public async Task<InvoiceLineImportPreview> ParseAsync(
        string sourceFilePath,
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

        var (text, encodingName) = Decode(bytes);
        var delimiter = DetectDelimiter(text);
        var records = ParseRecords(text, delimiter);
        if (records.Count == 0)
        {
            throw new InvalidDataException("Die CSV-Datei enthält keine Datensätze.");
        }

        var headerIndex = FindHeaderIndex(records);
        if (headerIndex < 0)
        {
            throw new InvalidDataException(
                "Es wurde keine Kopfzeile mit Beschreibung, Menge, Netto-Einzelpreis und Steuersatz erkannt.");
        }

        var headers = records[headerIndex].Fields.Select(NormalizeHeader).ToArray();
        var columns = CreateColumnMap(headers);
        var rows = new List<InvoiceLineImportRow>();
        var issues = new List<InvoiceLineImportIssue>();

        for (var index = headerIndex + 1; index < records.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var record = records[index];
            if (record.Fields.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            try
            {
                var description = Get(record.Fields, columns.Description).Trim();
                var quantity = ParseDecimal(
                    Get(record.Fields, columns.Quantity),
                    record.SourceLineNumber,
                    "Menge");
                var unit = NormalizeOptional(Get(record.Fields, columns.Unit));
                var unitPriceNet = ParseDecimal(
                    Get(record.Fields, columns.UnitPriceNet),
                    record.SourceLineNumber,
                    "Netto-Einzelpreis");
                var taxRate = ParseDecimal(
                    Get(record.Fields, columns.TaxRatePercent),
                    record.SourceLineNumber,
                    "Steuersatz");

                // Reuse the Domain aggregate's validation and deterministic
                // money rounding. Import must not create a second set of
                // subtly different financial rules.
                var validatedLine = InvoiceLine.Create(
                    rows.Count + 1,
                    description,
                    quantity,
                    unit,
                    unitPriceNet,
                    taxRate);

                rows.Add(new InvoiceLineImportRow(
                    record.SourceLineNumber,
                    new InvoiceLineRequest(
                        null,
                        validatedLine.Description,
                        validatedLine.Quantity,
                        validatedLine.Unit,
                        validatedLine.UnitPriceNet,
                        validatedLine.TaxRatePercent),
                    validatedLine.NetAmount,
                    validatedLine.TaxAmount,
                    validatedLine.GrossAmount));
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidDataException)
            {
                issues.Add(new InvoiceLineImportIssue(
                    record.SourceLineNumber,
                    exception.Message));
            }
        }

        if (rows.Count == 0 && issues.Count == 0)
        {
            issues.Add(new InvoiceLineImportIssue(
                null,
                "Nach der Kopfzeile wurden keine importierbaren Rechnungspositionen gefunden."));
        }

        return new InvoiceLineImportPreview(
            Path.GetFullPath(sourceFilePath),
            Path.GetFileName(sourceFilePath)
                ?? throw new InvalidDataException("Der Quelldateiname konnte nicht bestimmt werden."),
            bytes.LongLength,
            Convert.ToHexString(SHA256.HashData(bytes)),
            "CSV",
            encodingName,
            DelimiterDescription(delimiter),
            rows,
            issues);
    }

    private static CsvColumns CreateColumnMap(IReadOnlyList<string> headers)
    {
        var description = Find(headers, DescriptionAliases);
        var quantity = Find(headers, QuantityAliases);
        var unitPrice = Find(headers, UnitPriceAliases);
        var taxRate = Find(headers, TaxRateAliases);

        if (description < 0 || quantity < 0 || unitPrice < 0 || taxRate < 0)
        {
            throw new InvalidDataException(
                "Pflichtspalten fehlen. Erwartet werden Beschreibung, Menge, Netto-Einzelpreis und Steuersatz.");
        }

        return new CsvColumns(
            description,
            quantity,
            Find(headers, UnitAliases),
            unitPrice,
            taxRate);
    }

    private static int FindHeaderIndex(IReadOnlyList<CsvRecord> records)
    {
        // Some exports contain one or more metadata lines before the actual
        // header. Search only the first 25 records to avoid mistaking a later
        // free-text row for a header.
        var limit = Math.Min(records.Count, 25);
        for (var index = 0; index < limit; index++)
        {
            var headers = records[index].Fields.Select(NormalizeHeader).ToArray();
            if (Find(headers, DescriptionAliases) >= 0
                && Find(headers, QuantityAliases) >= 0
                && Find(headers, UnitPriceAliases) >= 0
                && Find(headers, TaxRateAliases) >= 0)
            {
                return index;
            }
        }

        return -1;
    }

    private static int Find(IReadOnlyList<string> headers, IEnumerable<string> aliases)
    {
        var normalizedAliases = aliases
            .Select(NormalizeHeader)
            .ToHashSet(StringComparer.Ordinal);

        for (var index = 0; index < headers.Count; index++)
        {
            if (normalizedAliases.Contains(headers[index]))
            {
                return index;
            }
        }

        return -1;
    }

    private static string Get(IReadOnlyList<string> row, int index)
        => index >= 0 && index < row.Count ? row[index] : string.Empty;

    private static string? NormalizeOptional(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static decimal ParseDecimal(string value, int sourceRowNumber, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidDataException($"CSV-Zeile {sourceRowNumber}: {fieldName} fehlt.");
        }

        var normalized = NormalizeDecimalText(value);
        if (!decimal.TryParse(
                normalized,
                NumberStyles.AllowLeadingSign
                | NumberStyles.AllowTrailingSign
                | NumberStyles.AllowDecimalPoint
                | NumberStyles.AllowParentheses,
                CultureInfo.InvariantCulture,
                out var result))
        {
            throw new InvalidDataException(
                $"CSV-Zeile {sourceRowNumber}: {fieldName} '{value.Trim()}' ist keine gültige Dezimalzahl.");
        }

        return result;
    }

    private static string NormalizeDecimalText(string value)
    {
        var text = value
            .Trim()
            .Replace("\u00A0", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("€", string.Empty, StringComparison.Ordinal)
            .Replace("EUR", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("%", string.Empty, StringComparison.Ordinal);

        var comma = text.LastIndexOf(',');
        var dot = text.LastIndexOf('.');
        if (comma >= 0 && dot >= 0)
        {
            // The right-most separator is treated as decimal separator; every
            // earlier separator is grouping. This handles both 1.234,56 and
            // 1,234.56 without depending on the current Windows locale.
            if (comma > dot)
            {
                text = text.Replace(".", string.Empty, StringComparison.Ordinal);
                text = ReplaceLast(text, ',', '.');
                text = text.Replace(",", string.Empty, StringComparison.Ordinal);
            }
            else
            {
                text = text.Replace(",", string.Empty, StringComparison.Ordinal);
            }
        }
        else if (comma >= 0)
        {
            text = ReplaceLast(text, ',', '.');
            text = text.Replace(",", string.Empty, StringComparison.Ordinal);
        }

        return text;
    }

    private static string ReplaceLast(string value, char oldCharacter, char newCharacter)
    {
        var index = value.LastIndexOf(oldCharacter);
        if (index < 0)
        {
            return value;
        }

        var characters = value.ToCharArray();
        characters[index] = newCharacter;
        return new string(characters);
    }

    private static (string Text, string EncodingName) Decode(byte[] bytes)
    {
        if (bytes.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF }))
        {
            return (Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3), "UTF-8 BOM");
        }

        if (bytes.AsSpan().StartsWith(new byte[] { 0xFF, 0xFE }))
        {
            return (Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2), "UTF-16 LE");
        }

        if (bytes.AsSpan().StartsWith(new byte[] { 0xFE, 0xFF }))
        {
            return (Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2), "UTF-16 BE");
        }

        try
        {
            return (new UTF8Encoding(false, true).GetString(bytes), "UTF-8");
        }
        catch (DecoderFallbackException)
        {
            // ISO-8859-1 is available without an additional code-page package
            // and is a safe byte-preserving fallback for legacy CSV exports.
            return (Encoding.Latin1.GetString(bytes), "ISO-8859-1");
        }
    }

    private static char DetectDelimiter(string text)
    {
        // Prefer the separator that actually produces a recognizable invoice
        // header. This is more reliable than inspecting only the first line,
        // because exports may contain metadata such as "Export, 28.08.2026"
        // before a semicolon-separated table.
        foreach (var candidate in new[] { ';', '\t', ',' })
        {
            var candidateRecords = ParseRecords(text, candidate);
            if (FindHeaderIndex(candidateRecords) >= 0)
            {
                return candidate;
            }
        }

        // If mandatory columns are missing, header recognition intentionally
        // fails. Still determine a plausible separator so the caller can emit
        // the more useful "missing header/columns" diagnostic afterwards.
        var bestDelimiter = '\0';
        var bestCount = 0;
        foreach (var line in ReadCandidateLines(text).Take(25))
        {
            foreach (var candidate in new[] { ';', '\t', ',' })
            {
                var count = CountOutsideQuotes(line, candidate);
                if (count > bestCount)
                {
                    bestCount = count;
                    bestDelimiter = candidate;
                }
            }
        }

        return bestCount > 0
            ? bestDelimiter
            : throw new InvalidDataException("CSV-Trennzeichen konnte nicht erkannt werden.");
    }

    private static IEnumerable<string> ReadCandidateLines(string text)
    {
        using var reader = new StringReader(text);
        while (reader.ReadLine() is { } line)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                yield return line;
            }
        }
    }

    private static int CountOutsideQuotes(string line, char delimiter)
    {
        var count = 0;
        var inQuotes = false;
        for (var index = 0; index < line.Length; index++)
        {
            if (line[index] == '"')
            {
                if (inQuotes && index + 1 < line.Length && line[index + 1] == '"')
                {
                    index++;
                    continue;
                }

                inQuotes = !inQuotes;
                continue;
            }

            if (!inQuotes && line[index] == delimiter)
            {
                count++;
            }
        }

        return count;
    }

    private static List<CsvRecord> ParseRecords(string text, char delimiter)
    {
        var records = new List<CsvRecord>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var currentLine = 1;
        var recordStartLine = 1;

        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (character == '"')
            {
                if (inQuotes && index + 1 < text.Length && text[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }

                continue;
            }

            if (!inQuotes && character == delimiter)
            {
                fields.Add(field.ToString());
                field.Clear();
                continue;
            }

            if (!inQuotes && (character == '\r' || character == '\n'))
            {
                if (character == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                {
                    index++;
                }

                fields.Add(field.ToString());
                field.Clear();
                records.Add(new CsvRecord(recordStartLine, fields));
                fields = [];
                currentLine++;
                recordStartLine = currentLine;
                continue;
            }

            if (character == '\r' || character == '\n')
            {
                // Newlines inside a quoted field are data and are normalized to
                // a single LF. Keep source-line tracking correct for diagnostics.
                if (character == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                {
                    index++;
                }

                field.Append('\n');
                currentLine++;
                continue;
            }

            field.Append(character);
        }

        if (inQuotes)
        {
            throw new InvalidDataException("Die CSV-Datei enthält ein nicht geschlossenes Anführungszeichen.");
        }

        if (field.Length > 0 || fields.Count > 0)
        {
            fields.Add(field.ToString());
            records.Add(new CsvRecord(recordStartLine, fields));
        }

        return records;
    }

    private static string NormalizeHeader(string value)
    {
        var normalized = value
            .Trim()
            .ToLowerInvariant()
            .Replace("ä", "a", StringComparison.Ordinal)
            .Replace("ö", "o", StringComparison.Ordinal)
            .Replace("ü", "u", StringComparison.Ordinal)
            .Replace("ß", "ss", StringComparison.Ordinal);

        var result = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (char.IsLetterOrDigit(character))
            {
                result.Append(character);
            }
        }

        return result.ToString();
    }

    private static string DelimiterDescription(char delimiter)
        => delimiter switch
        {
            ';' => "Semikolon (;)",
            ',' => "Komma (,)" ,
            '\t' => "Tabulator",
            _ => delimiter.ToString(),
        };

    private sealed record CsvColumns(
        int Description,
        int Quantity,
        int Unit,
        int UnitPriceNet,
        int TaxRatePercent);

    private sealed record CsvRecord(
        int SourceLineNumber,
        IReadOnlyList<string> Fields);
}
