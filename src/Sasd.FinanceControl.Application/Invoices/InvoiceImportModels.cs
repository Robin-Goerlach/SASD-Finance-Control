namespace Sasd.FinanceControl.Application.Invoices;

/// <summary>
/// One successfully parsed source row of an invoice-line import.
/// </summary>
public sealed record InvoiceLineImportRow(
    int SourceRowNumber,
    InvoiceLineRequest Line,
    decimal NetAmount,
    decimal TaxAmount,
    decimal GrossAmount);

/// <summary>
/// Describes a row-level problem that prevents a CSV preview from being applied.
/// </summary>
public sealed record InvoiceLineImportIssue(
    int? SourceRowNumber,
    string Message);

/// <summary>
/// Complete, non-persistent preview of an invoice-line file.
/// </summary>
/// <remarks>
/// Import is intentionally all-or-nothing. A preview can only be applied when
/// at least one line was parsed and no issue remains. This avoids silently
/// dropping malformed financial rows while still giving the user exact source
/// row numbers for correction.
/// </remarks>
public sealed record InvoiceLineImportPreview(
    string SourceFilePath,
    string SourceFileName,
    long FileLength,
    string Sha256Hash,
    string Format,
    string EncodingName,
    string DelimiterDescription,
    IReadOnlyList<InvoiceLineImportRow> Rows,
    IReadOnlyList<InvoiceLineImportIssue> Issues)
{
    /// <summary>Gets whether the complete preview may be applied to an invoice.</summary>
    public bool CanImport => Rows.Count > 0 && Issues.Count == 0;

    /// <summary>Gets the deterministic net total of all valid preview rows.</summary>
    public decimal NetAmount => Rows.Sum(row => row.NetAmount);

    /// <summary>Gets the deterministic tax total of all valid preview rows.</summary>
    public decimal TaxAmount => Rows.Sum(row => row.TaxAmount);

    /// <summary>Gets the deterministic gross total of all valid preview rows.</summary>
    public decimal GrossAmount => Rows.Sum(row => row.GrossAmount);
}
