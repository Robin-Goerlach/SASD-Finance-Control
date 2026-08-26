using Sasd.FinanceControl.Application.BankAccounts;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Banking;

/// <summary>
/// Coordinates preview, immutable CSV statement import, duplicate detection and
/// read-only Banking queries.
/// </summary>
public sealed class BankingService
{
    private readonly IBankingRepository _bankingRepository;
    private readonly IBankAccountRepository _bankAccounts;
    private readonly IBankStatementFileImporter _fileImporter;
    private readonly DocumentArchiveService _documentArchive;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the Banking application service.</summary>
    public BankingService(
        IBankingRepository bankingRepository,
        IBankAccountRepository bankAccounts,
        IBankStatementFileImporter fileImporter,
        DocumentArchiveService documentArchive,
        IApplicationClock clock)
    {
        _bankingRepository = bankingRepository;
        _bankAccounts = bankAccounts;
        _fileImporter = fileImporter;
        _documentArchive = documentArchive;
        _clock = clock;
    }

    /// <summary>Parses and analyzes a CSV file without changing persistent data.</summary>
    public async Task<BankStatementImportPreview> PreviewCsvImportAsync(
        Guid bankAccountId,
        string sourceFilePath,
        CancellationToken cancellationToken = default)
    {
        var account = await RequireBankAccountAsync(bankAccountId, cancellationToken).ConfigureAwait(false);
        var parsed = await _fileImporter
            .ParseAsync(sourceFilePath, account.CurrencyCode, cancellationToken)
            .ConfigureAwait(false);
        var prepared = PrepareTransactions(account.Id, parsed.Transactions, _clock.UtcNow);
        var hashes = prepared.Select(item => item.Transaction.TransactionHash).ToArray();
        var existingHashes = await _bankingRepository
            .GetExistingTransactionHashesAsync(hashes, cancellationToken)
            .ConfigureAwait(false);
        var existingStatement = await _bankingRepository
            .GetStatementByFileHashAsync(account.Id, parsed.FileSha256, cancellationToken)
            .ConfigureAwait(false);

        var rows = prepared.Select(item => new BankStatementPreviewRow(
            item.SourceRowNumber,
            item.Transaction.BookingDate,
            item.Transaction.ValueDate,
            item.Transaction.Amount,
            item.Transaction.CurrencyCode,
            item.Transaction.Direction,
            item.Transaction.RawDescription,
            item.Transaction.CounterpartyName,
            existingHashes.Contains(item.Transaction.TransactionHash))).ToArray();

        return new BankStatementImportPreview(
            account.Id,
            account.DisplayName,
            parsed.SourceFilePath,
            parsed.SourceFileName,
            parsed.FileSha256,
            parsed.EncodingName,
            parsed.DelimiterDescription,
            parsed.PeriodFrom,
            parsed.PeriodTo,
            parsed.CurrencyCode,
            prepared.Count,
            rows.Count(row => row.WillReuseExistingTransaction),
            existingStatement is not null,
            prepared.Where(item => item.Transaction.Direction == "debit").Sum(item => Math.Abs(item.Transaction.Amount)),
            prepared.Where(item => item.Transaction.Direction == "credit").Sum(item => Math.Abs(item.Transaction.Amount)),
            rows,
            parsed.Warnings);
    }

    /// <summary>
    /// Imports a CSV statement. The source file is archived first; the statement
    /// and transaction graph is then committed atomically by the Banking repository.
    /// </summary>
    public async Task<BankStatementImportResult> ImportCsvAsync(
        Guid bankAccountId,
        string sourceFilePath,
        CancellationToken cancellationToken = default)
    {
        var account = await RequireBankAccountAsync(bankAccountId, cancellationToken).ConfigureAwait(false);
        var parsed = await _fileImporter
            .ParseAsync(sourceFilePath, account.CurrencyCode, cancellationToken)
            .ConfigureAwait(false);

        var duplicateStatement = await _bankingRepository
            .GetStatementByFileHashAsync(account.Id, parsed.FileSha256, cancellationToken)
            .ConfigureAwait(false);
        if (duplicateStatement is not null)
        {
            return new BankStatementImportResult(
                duplicateStatement.Id,
                WasAlreadyImported: true,
                parsed.Transactions.Count,
                NewTransactionCount: 0,
                ReusedTransactionCount: parsed.Transactions.Count,
                duplicateStatement.OriginalDocumentId);
        }

        // The exact original bytes become a Milestone 3 archive document before
        // the financial import is persisted. A retry safely reuses that document
        // because the archive itself is content-addressed by SHA-256.
        var archived = await _documentArchive.ImportAsync(
            new ImportDocumentRequest(
                parsed.SourceFilePath,
                DocumentType.BankStatement,
                parsed.PeriodTo,
                $"Banking {parsed.ImportSource}",
                $"Automatisch archiviert beim Kontoauszugsimport für {account.DisplayName}.",
                SupplierId: null),
            cancellationToken).ConfigureAwait(false);

        var importedAtUtc = _clock.UtcNow;
        var statement = BankStatement.Create(
            account.Id,
            parsed.SourceFileName,
            parsed.FileSha256,
            parsed.ImportSource,
            archived.Document.Id,
            parsed.PeriodFrom,
            parsed.PeriodTo,
            statementNumber: null,
            parsed.OpeningBalance,
            parsed.ClosingBalance,
            parsed.CurrencyCode,
            importedAtUtc);

        var prepared = PrepareTransactions(account.Id, parsed.Transactions, importedAtUtc);
        var persistence = await _bankingRepository
            .ImportAsync(statement, prepared, cancellationToken)
            .ConfigureAwait(false);

        return new BankStatementImportResult(
            persistence.Statement.Id,
            persistence.WasAlreadyImported,
            persistence.TransactionCount,
            persistence.NewTransactionCount,
            persistence.ReusedTransactionCount,
            persistence.Statement.OriginalDocumentId);
    }

    /// <summary>Searches statement imports and resolves readable account names.</summary>
    public async Task<IReadOnlyList<BankStatementListItem>> SearchStatementsAsync(
        BankStatementSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        var summaries = await _bankingRepository.SearchStatementsAsync(criteria, cancellationToken).ConfigureAwait(false);
        var names = await ResolveAccountNamesAsync(summaries.Select(item => item.Statement.BankAccountId), cancellationToken)
            .ConfigureAwait(false);

        return summaries.Select(summary => new BankStatementListItem(
            summary.Statement.Id,
            summary.Statement.BankAccountId,
            names.GetValueOrDefault(summary.Statement.BankAccountId, "[unbekanntes Konto]"),
            summary.Statement.SourceFileName,
            summary.Statement.FileSha256,
            summary.Statement.PeriodFrom,
            summary.Statement.PeriodTo,
            summary.Statement.StatementNumber,
            summary.Statement.CurrencyCode,
            summary.TransactionCount,
            summary.Statement.ImportedAtUtc)).ToArray();
    }

    /// <summary>Searches immutable bank transactions and resolves readable account names.</summary>
    public async Task<IReadOnlyList<BankTransactionListItem>> SearchTransactionsAsync(
        BankTransactionSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        var transactions = await _bankingRepository.SearchTransactionsAsync(criteria, cancellationToken).ConfigureAwait(false);
        var names = await ResolveAccountNamesAsync(transactions.Select(item => item.BankAccountId), cancellationToken)
            .ConfigureAwait(false);

        return transactions.Select(transaction => new BankTransactionListItem(
            transaction.Id,
            transaction.BankAccountId,
            names.GetValueOrDefault(transaction.BankAccountId, "[unbekanntes Konto]"),
            transaction.BookingDate,
            transaction.ValueDate,
            transaction.Amount,
            transaction.CurrencyCode,
            transaction.Direction,
            transaction.RawDescription,
            transaction.CounterpartyName,
            transaction.CounterpartyIban,
            transaction.MandateReference,
            transaction.EndToEndId,
            transaction.BankReference,
            transaction.IsReversal,
            transaction.TransactionHash)).ToArray();
    }

    private static IReadOnlyList<BankStatementTransactionImport> PrepareTransactions(
        Guid bankAccountId,
        IReadOnlyList<ParsedBankTransactionRow> rows,
        DateTimeOffset importedAtUtc)
    {
        var occurrenceCounters = new Dictionary<string, int>(StringComparer.Ordinal);
        var result = new List<BankStatementTransactionImport>(rows.Count);

        foreach (var row in rows)
        {
            var occurrenceKey = BankingFingerprint.CreateOccurrenceKey(bankAccountId, row);
            occurrenceCounters.TryGetValue(occurrenceKey, out var occurrence);
            occurrence++;
            occurrenceCounters[occurrenceKey] = occurrence;

            var hash = BankingFingerprint.Create(bankAccountId, row, occurrence);
            var transaction = BankTransaction.Create(
                bankAccountId,
                row.BookingDate,
                row.ValueDate,
                row.Amount,
                row.CurrencyCode,
                row.Direction,
                row.RawDescription,
                row.CounterpartyName,
                row.CounterpartyIban,
                row.MandateReference,
                row.EndToEndId,
                row.BankReference,
                hash,
                row.IsReversal,
                importedAtUtc);
            result.Add(new BankStatementTransactionImport(transaction, row.SourceRowNumber));
        }

        return result;
    }

    private async Task<BankAccount> RequireBankAccountAsync(Guid id, CancellationToken cancellationToken)
        => await _bankAccounts.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
           ?? throw new ArgumentException("Das ausgewählte Bankkonto wurde nicht gefunden.", nameof(id));

    private async Task<Dictionary<Guid, string>> ResolveAccountNamesAsync(
        IEnumerable<Guid> accountIds,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, string>();
        foreach (var accountId in accountIds.Distinct())
        {
            var account = await _bankAccounts.GetByIdAsync(accountId, cancellationToken).ConfigureAwait(false);
            if (account is not null)
            {
                result[accountId] = account.DisplayName;
            }
        }

        return result;
    }
}
