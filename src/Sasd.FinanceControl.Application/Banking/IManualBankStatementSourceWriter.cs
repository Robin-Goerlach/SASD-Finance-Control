namespace Sasd.FinanceControl.Application.Banking;

/// <summary>
/// Creates a temporary, human-readable evidence file for a manually entered
/// bank statement. The file is archived before the temporary copy is removed.
/// </summary>
public interface IManualBankStatementSourceWriter
{
    /// <summary>Writes a deterministic CSV representation and returns its temporary path.</summary>
    Task<string> WriteAsync(
        ManualBankStatementRequest request,
        string currencyCode,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the temporary source file and its private staging directory.</summary>
    Task DeleteAsync(string filePath, CancellationToken cancellationToken = default);
}
