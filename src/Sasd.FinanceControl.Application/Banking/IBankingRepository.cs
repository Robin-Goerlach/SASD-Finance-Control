using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Banking;

/// <summary>Persistence port for immutable Banking milestone data.</summary>
public interface IBankingRepository
{
    /// <summary>Finds an existing import of the same source bytes for one account.</summary>
    Task<BankStatement?> GetStatementByFileHashAsync(
        Guid bankAccountId,
        string fileSha256,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the subset of supplied transaction hashes already persisted.</summary>
    Task<IReadOnlySet<string>> GetExistingTransactionHashesAsync(
        IReadOnlyCollection<string> transactionHashes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically persists the statement, reuses existing immutable transactions
    /// by fingerprint and creates the statement-to-transaction relationships.
    /// </summary>
    Task<BankStatementPersistenceResult> ImportAsync(
        BankStatement statement,
        IReadOnlyList<BankStatementTransactionImport> transactions,
        CancellationToken cancellationToken = default);

    /// <summary>Searches imported statements.</summary>
    Task<IReadOnlyList<BankStatementSummary>> SearchStatementsAsync(
        BankStatementSearchCriteria criteria,
        CancellationToken cancellationToken = default);

    /// <summary>Gets one immutable bank transaction by persistence id.</summary>
    Task<BankTransaction?> GetTransactionByIdAsync(
        int bankTransactionId,
        CancellationToken cancellationToken = default);

    /// <summary>Searches immutable transactions.</summary>
    Task<IReadOnlyList<BankTransaction>> SearchTransactionsAsync(
        BankTransactionSearchCriteria criteria,
        CancellationToken cancellationToken = default);
}
