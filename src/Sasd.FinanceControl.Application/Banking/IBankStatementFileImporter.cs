namespace Sasd.FinanceControl.Application.Banking;

/// <summary>
/// Port implemented by format-specific adapters that decode bank statement files.
/// </summary>
public interface IBankStatementFileImporter
{
    /// <summary>Parses a source file without persisting any financial data.</summary>
    Task<ParsedBankStatementFile> ParseAsync(
        string sourceFilePath,
        string defaultCurrencyCode,
        CancellationToken cancellationToken = default);
}
