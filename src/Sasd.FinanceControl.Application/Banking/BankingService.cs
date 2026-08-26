using Sasd.FinanceControl.Application.BankAccounts;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Banking;

/// <summary>
/// Coordinates preview, immutable statement capture, duplicate detection and
/// read-only Banking queries.
/// </summary>
public sealed class BankingService
{
    private readonly IBankingRepository _bankingRepository;
    private readonly IBankAccountRepository _bankAccounts;
    private readonly IBankStatementFileImporter _fileImporter;
    private readonly IManualBankStatementSourceWriter _manualSourceWriter;
    private readonly DocumentArchiveService _documentArchive;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the Banking application service.</summary>
    public BankingService(
        IBankingRepository bankingRepository,
        IBankAccountRepository bankAccounts,
        IBankStatementFileImporter fileImporter,
        IManualBankStatementSourceWriter manualSourceWriter,
        DocumentArchiveService documentArchive,
        IApplicationClock clock)
    {
        _bankingRepository = bankingRepository;
        _bankAccounts = bankAccounts;
        _fileImporter = fileImporter;
        _manualSourceWriter = manualSourceWriter;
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
            parsed.StatementNumber,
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
    /// Imports a CSV statement. The exact source bytes are archived before the
    /// statement and transaction graph becomes immutable Banking truth.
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

        return await PersistStatementAsync(
            account,
            parsed.SourceFilePath,
            parsed.SourceFileName,
            parsed.FileSha256,
            parsed.ImportSource,
            parsed.PeriodFrom,
            parsed.PeriodTo,
            parsed.StatementNumber,
            parsed.OpeningBalance,
            parsed.ClosingBalance,
            parsed.CurrencyCode,
            parsed.Transactions,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Finalizes a user-entered statement into the same immutable tables used by
    /// imported CSV statements.
    /// </summary>
    /// <remarks>
    /// Before persistence a deterministic CSV snapshot of the manual entry is
    /// archived. This makes the provenance explicit without pretending that the
    /// generated snapshot is an original bank export.
    /// </remarks>
    public async Task<BankStatementImportResult> CreateManualStatementAsync(
        ManualBankStatementRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var account = await RequireBankAccountAsync(request.BankAccountId, cancellationToken).ConfigureAwait(false);
        var normalized = NormalizeManualRequest(request, account.CurrencyCode);
        string? temporaryFile = null;

        try
        {
            temporaryFile = await _manualSourceWriter
                .WriteAsync(normalized.Request, account.CurrencyCode, cancellationToken)
                .ConfigureAwait(false);

            // The writer output is deliberately parsed by the regular CSV
            // adapter as a second validation boundary. Manual and imported data
            // therefore reach persistence through the same transaction parser.
            var parsed = await _fileImporter
                .ParseAsync(temporaryFile, account.CurrencyCode, cancellationToken)
                .ConfigureAwait(false);

            return await PersistStatementAsync(
                account,
                parsed.SourceFilePath,
                parsed.SourceFileName,
                parsed.FileSha256,
                "Manual",
                normalized.Request.PeriodFrom,
                normalized.Request.PeriodTo,
                normalized.Request.StatementNumber,
                normalized.Request.OpeningBalance,
                normalized.Request.ClosingBalance,
                parsed.CurrencyCode,
                parsed.Transactions,
                cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(temporaryFile))
            {
                // Cleanup must still run after a cancelled import. The archived
                // content is already safe at that point; the staging file has no
                // business value and must not accumulate in %TEMP%.
                await _manualSourceWriter.DeleteAsync(temporaryFile, CancellationToken.None).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Searches statement imports/captures and resolves readable account names.</summary>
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
            summary.Statement.ImportSource,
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

    private async Task<BankStatementImportResult> PersistStatementAsync(
        BankAccount account,
        string sourceFilePath,
        string sourceFileName,
        string fileSha256,
        string importSource,
        DateOnly? periodFrom,
        DateOnly? periodTo,
        string? statementNumber,
        decimal? openingBalance,
        decimal? closingBalance,
        string currencyCode,
        IReadOnlyList<ParsedBankTransactionRow> rows,
        CancellationToken cancellationToken)
    {
        var duplicateStatement = await _bankingRepository
            .GetStatementByFileHashAsync(account.Id, fileSha256, cancellationToken)
            .ConfigureAwait(false);
        if (duplicateStatement is not null)
        {
            return new BankStatementImportResult(
                duplicateStatement.Id,
                WasAlreadyImported: true,
                rows.Count,
                NewTransactionCount: 0,
                ReusedTransactionCount: rows.Count,
                duplicateStatement.OriginalDocumentId);
        }

        var archived = await _documentArchive.ImportAsync(
            new ImportDocumentRequest(
                sourceFilePath,
                DocumentType.BankStatement,
                periodTo,
                $"Banking {importSource}",
                importSource.Equals("Manual", StringComparison.OrdinalIgnoreCase)
                    ? $"Von SASD Finance Control erzeugter Nachweis der manuell erfassten Bankdaten für {account.DisplayName}."
                    : $"Automatisch archiviert beim Kontoauszugsimport für {account.DisplayName}.",
                SupplierId: null),
            cancellationToken).ConfigureAwait(false);

        var importedAtUtc = _clock.UtcNow;
        var statement = BankStatement.Create(
            account.Id,
            sourceFileName,
            fileSha256,
            importSource,
            archived.Document.Id,
            periodFrom,
            periodTo,
            statementNumber,
            openingBalance,
            closingBalance,
            currencyCode,
            importedAtUtc);

        var prepared = PrepareTransactions(account.Id, rows, importedAtUtc);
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

    private static ManualNormalizationResult NormalizeManualRequest(
        ManualBankStatementRequest request,
        string currencyCode)
    {
        if (request.BankAccountId == Guid.Empty)
        {
            throw new ArgumentException("Ein Bankkonto ist erforderlich.", nameof(request));
        }
        if (request.PeriodFrom > request.PeriodTo)
        {
            throw new ArgumentException("Der Beginn des Kontoauszugszeitraums liegt nach dem Ende.", nameof(request));
        }
        if (request.Transactions.Count == 0)
        {
            throw new ArgumentException("Ein manueller Kontoauszug benötigt mindestens eine Buchungszeile.", nameof(request));
        }
        if (!string.IsNullOrWhiteSpace(request.StatementNumber) && request.StatementNumber.Trim().Length > 100)
        {
            throw new ArgumentException("Die Kontoauszugsnummer darf höchstens 100 Zeichen enthalten.", nameof(request));
        }

        var transactions = new List<ManualBankTransactionRequest>(request.Transactions.Count);
        foreach (var item in request.Transactions)
        {
            if (item.BookingDate < request.PeriodFrom || item.BookingDate > request.PeriodTo)
            {
                throw new ArgumentException(
                    $"Die Buchung vom {item.BookingDate:dd.MM.yyyy} liegt außerhalb des Kontoauszugszeitraums.",
                    nameof(request));
            }
            if (item.Amount == 0m)
            {
                throw new ArgumentException("Eine manuelle Buchung darf keinen Betrag von 0,00 haben.", nameof(request));
            }
            if (string.IsNullOrWhiteSpace(item.RawDescription))
            {
                throw new ArgumentException("Jede manuelle Buchung benötigt einen Verwendungs-/Originaltext.", nameof(request));
            }

            var direction = item.Direction.Trim().ToLowerInvariant();
            if (direction is not ("debit" or "credit"))
            {
                throw new ArgumentException("Die Buchungsrichtung muss Soll oder Haben sein.", nameof(request));
            }

            var amount = direction == "debit" ? -Math.Abs(item.Amount) : Math.Abs(item.Amount);
            transactions.Add(item with
            {
                Amount = amount,
                Direction = direction,
                RawDescription = item.RawDescription.Trim(),
            });
        }

        if (request.OpeningBalance is decimal opening && request.ClosingBalance is decimal closing)
        {
            var expectedClosing = decimal.Round(
                opening + transactions.Sum(item => item.Amount),
                2,
                MidpointRounding.AwayFromZero);
            var actualClosing = decimal.Round(closing, 2, MidpointRounding.AwayFromZero);
            if (expectedClosing != actualClosing)
            {
                throw new ArgumentException(
                    $"Anfangssaldo plus Buchungen ergibt {expectedClosing:N2}, der eingegebene Endsaldo ist jedoch {actualClosing:N2}.",
                    nameof(request));
            }
        }

        // Force validation of the account currency shape at this boundary even
        // though the BankAccount aggregate already guarantees it.
        _ = currencyCode.Length == 3
            ? currencyCode
            : throw new ArgumentException("Die Kontowährung ist ungültig.", nameof(currencyCode));

        return new ManualNormalizationResult(request with
        {
            StatementNumber = string.IsNullOrWhiteSpace(request.StatementNumber) ? null : request.StatementNumber.Trim(),
            Transactions = transactions,
        });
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

    private sealed record ManualNormalizationResult(ManualBankStatementRequest Request);
}
