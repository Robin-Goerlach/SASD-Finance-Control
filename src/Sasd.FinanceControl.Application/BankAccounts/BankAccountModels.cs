namespace Sasd.FinanceControl.Application.BankAccounts;

/// <summary>Input for creating bank-account master data.</summary>
public sealed record CreateBankAccountRequest(
    string DisplayName,
    string BankName,
    string AccountHolder,
    string Iban,
    string? Bic,
    string CurrencyCode,
    string? Notes);

/// <summary>Input for editing bank-account master data.</summary>
public sealed record UpdateBankAccountRequest(
    Guid Id,
    string DisplayName,
    string BankName,
    string AccountHolder,
    string Iban,
    string? Bic,
    string CurrencyCode,
    string? Notes);

/// <summary>Bank-account representation used by list/editor UI.</summary>
public sealed record BankAccountItem(
    Guid Id,
    string DisplayName,
    string BankName,
    string AccountHolder,
    string Iban,
    string? Bic,
    string CurrencyCode,
    string? Notes,
    bool IsActive);
