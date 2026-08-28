namespace Sasd.FinanceControl.Application.Invoices;

/// <summary>
/// Port for format-specific adapters that import invoice line items from a file.
/// </summary>
/// <remarks>
/// The Application layer deliberately knows only the normalized preview model.
/// Concrete CSV parsing remains in <c>Sasd.FinanceControl.Import</c>, keeping the
/// invoice use cases independent from a particular exchange format.
/// </remarks>
public interface IInvoiceLineFileImporter
{
    /// <summary>
    /// Parses a source file into a non-persistent preview.
    /// </summary>
    /// <param name="sourceFilePath">Absolute or relative path to the source file.</param>
    /// <param name="cancellationToken">Token used to cancel file I/O and parsing.</param>
    /// <returns>A preview containing normalized lines and row-level diagnostics.</returns>
    Task<InvoiceLineImportPreview> ParseAsync(
        string sourceFilePath,
        CancellationToken cancellationToken = default);
}
