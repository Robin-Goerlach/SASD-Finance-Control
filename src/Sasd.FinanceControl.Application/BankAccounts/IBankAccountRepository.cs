using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.BankAccounts;

/// <summary>Persistence abstraction for bank-account master data.</summary>
public interface IBankAccountRepository
{
    /// <summary>Adds bank-account master data.</summary>
    Task AddAsync(BankAccount account, CancellationToken cancellationToken = default);

    /// <summary>Persists changes to bank-account master data.</summary>
    Task UpdateAsync(BankAccount account, CancellationToken cancellationToken = default);

    /// <summary>Reads one account by id.</summary>
    Task<BankAccount?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Searches account master data.</summary>
    Task<IReadOnlyList<BankAccount>> SearchAsync(
        string? searchText,
        bool includeInactive,
        CancellationToken cancellationToken = default);
}
