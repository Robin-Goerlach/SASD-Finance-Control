using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Banking;

/// <summary>One decoded transaction row supplied by a statement-file importer.</summary>
public sealed record ParsedBankTransactionRow(
    int SourceRowNumber,
    DateOnly BookingDate,
    DateOnly? ValueDate,
    decimal Amount,
    string CurrencyCode,
    string Direction,
    string RawDescription,
    string? CounterpartyName,
    string? CounterpartyIban,
    string? MandateReference,
    string? EndToEndId,
    string? BankReference,
    bool IsReversal);

/// <summary>Result produced by a format-specific statement-file importer.</summary>
public sealed record ParsedBankStatementFile(
    string SourceFilePath,
    string SourceFileName,
    string FileSha256,
    string ImportSource,
    string EncodingName,
    string DelimiterDescription,
    DateOnly? PeriodFrom,
    DateOnly? PeriodTo,
    string? StatementNumber,
    decimal? OpeningBalance,
    decimal? ClosingBalance,
    string CurrencyCode,
    IReadOnlyList<ParsedBankTransactionRow> Transactions,
    IReadOnlyList<string> Warnings);

/// <summary>Preview shown before immutable banking data is committed.</summary>
public sealed record BankStatementImportPreview(
    Guid BankAccountId,
    string BankAccountDisplayName,
    string SourceFilePath,
    string SourceFileName,
    string FileSha256,
    string EncodingName,
    string DelimiterDescription,
    DateOnly? PeriodFrom,
    DateOnly? PeriodTo,
    string? StatementNumber,
    string CurrencyCode,
    int TransactionCount,
    int ExistingTransactionCount,
    bool StatementAlreadyImported,
    decimal DebitTotal,
    decimal CreditTotal,
    IReadOnlyList<BankStatementPreviewRow> Rows,
    IReadOnlyList<string> Warnings);

/// <summary>Compact preview row for the confirmation dialog.</summary>
public sealed record BankStatementPreviewRow(
    int SourceRowNumber,
    DateOnly BookingDate,
    DateOnly? ValueDate,
    decimal Amount,
    string CurrencyCode,
    string Direction,
    string RawDescription,
    string? CounterpartyName,
    bool WillReuseExistingTransaction);

/// <summary>Result of a committed statement import.</summary>
public sealed record BankStatementImportResult(
    Guid StatementId,
    bool WasAlreadyImported,
    int TransactionCount,
    int NewTransactionCount,
    int ReusedTransactionCount,
    Guid? OriginalDocumentId);

/// <summary>Search criteria for immutable statement imports.</summary>
public sealed record BankStatementSearchCriteria(Guid? BankAccountId, string? SearchText);

/// <summary>Search criteria for immutable bank transactions.</summary>
public sealed record BankTransactionSearchCriteria(
    Guid? BankAccountId,
    DateOnly? From,
    DateOnly? To,
    string? SearchText,
    string? Direction);

/// <summary>List item used by statement views.</summary>
public sealed record BankStatementListItem(
    Guid Id,
    Guid BankAccountId,
    string BankAccountDisplayName,
    string SourceFileName,
    string FileSha256,
    string ImportSource,
    DateOnly? PeriodFrom,
    DateOnly? PeriodTo,
    string? StatementNumber,
    string CurrencyCode,
    int TransactionCount,
    DateTimeOffset ImportedAtUtc);

/// <summary>List item used by transaction views.</summary>
public sealed record BankTransactionListItem(
    int Id,
    Guid BankAccountId,
    string BankAccountDisplayName,
    DateOnly BookingDate,
    DateOnly? ValueDate,
    decimal Amount,
    string CurrencyCode,
    string Direction,
    string RawDescription,
    string? CounterpartyName,
    string? CounterpartyIban,
    string? MandateReference,
    string? EndToEndId,
    string? BankReference,
    bool IsReversal,
    string TransactionHash);

/// <summary>Associates a transaction with its row in one imported statement.</summary>
public sealed record BankStatementTransactionImport(BankTransaction Transaction, int SourceRowNumber);

/// <summary>Repository result for an atomic statement/transaction import.</summary>
public sealed record BankStatementPersistenceResult(
    BankStatement Statement,
    bool WasAlreadyImported,
    int TransactionCount,
    int NewTransactionCount,
    int ReusedTransactionCount);

/// <summary>Repository statement projection including the number of linked transactions.</summary>
public sealed record BankStatementSummary(BankStatement Statement, int TransactionCount);

/// <summary>One user-entered transaction for a manual bank statement.</summary>
public sealed record ManualBankTransactionRequest(
    DateOnly BookingDate,
    DateOnly? ValueDate,
    decimal Amount,
    string Direction,
    string RawDescription,
    string? CounterpartyName,
    string? CounterpartyIban,
    string? MandateReference,
    string? EndToEndId,
    string? BankReference,
    bool IsReversal);

/// <summary>
/// Complete manual statement entered by the user before it is finalized into
/// the same immutable banking model used for imported statements.
/// </summary>
public sealed record ManualBankStatementRequest(
    Guid BankAccountId,
    string? StatementNumber,
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    decimal? OpeningBalance,
    decimal? ClosingBalance,
    IReadOnlyList<ManualBankTransactionRequest> Transactions);
