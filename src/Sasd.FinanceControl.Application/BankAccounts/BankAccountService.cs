using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.BankAccounts;

/// <summary>
/// Coordinates bank-account master-data use cases. No online-banking access is
/// performed here or in Milestone 2.
/// </summary>
public sealed class BankAccountService
{
    private readonly IBankAccountRepository _repository;

    /// <summary>Initializes the service.</summary>
    public BankAccountService(IBankAccountRepository repository)
    {
        _repository = repository;
    }

    /// <summary>Creates bank-account master data.</summary>
    public async Task<BankAccountItem> CreateAsync(
        CreateBankAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var account = BankAccount.Create(
            request.DisplayName,
            request.BankName,
            request.AccountHolder,
            request.Iban,
            request.Bic,
            request.CurrencyCode,
            request.Notes);

        await _repository.AddAsync(account, cancellationToken).ConfigureAwait(false);
        return ToItem(account);
    }

    /// <summary>Updates bank-account master data.</summary>
    public async Task<BankAccountItem> UpdateAsync(
        UpdateBankAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var account = await GetRequiredAsync(request.Id, cancellationToken).ConfigureAwait(false);

        account.Update(
            request.DisplayName,
            request.BankName,
            request.AccountHolder,
            request.Iban,
            request.Bic,
            request.CurrencyCode,
            request.Notes);

        await _repository.UpdateAsync(account, cancellationToken).ConfigureAwait(false);
        return ToItem(account);
    }

    /// <summary>Activates or deactivates a bank account.</summary>
    public async Task SetActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        var account = await GetRequiredAsync(id, cancellationToken).ConfigureAwait(false);
        if (isActive)
        {
            account.Activate();
        }
        else
        {
            account.Deactivate();
        }

        await _repository.UpdateAsync(account, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Searches account master data for list presentation.</summary>
    public async Task<IReadOnlyList<BankAccountItem>> SearchAsync(
        string? searchText,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var accounts = await _repository
            .SearchAsync(searchText, includeInactive, cancellationToken)
            .ConfigureAwait(false);

        return accounts.Select(ToItem).ToArray();
    }

    private async Task<BankAccount> GetRequiredAsync(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A bank-account id is required.", nameof(id));
        }

        return await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Das ausgewählte Bankkonto wurde nicht gefunden.");
    }

    private static BankAccountItem ToItem(BankAccount account)
        => new(
            account.Id,
            account.DisplayName,
            account.BankName,
            account.AccountHolder,
            account.Iban,
            account.Bic,
            account.CurrencyCode,
            account.Notes,
            account.IsActive);
}
