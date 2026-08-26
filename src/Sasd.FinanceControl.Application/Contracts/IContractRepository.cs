using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Contracts;

/// <summary>
/// Persistence boundary for contract and subscription data.
/// </summary>
public interface IContractRepository
{
    /// <summary>Atomically reserves the next human-readable SASD contract number.</summary>
    Task<string> ReserveNextContractNumberAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds a new contract.</summary>
    Task AddAsync(Contract contract, CancellationToken cancellationToken = default);

    /// <summary>Updates editable data of an existing contract.</summary>
    Task UpdateAsync(Contract contract, CancellationToken cancellationToken = default);

    /// <summary>Gets one contract by technical identifier.</summary>
    Task<Contract?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Searches contracts using optional filters.</summary>
    Task<IReadOnlyList<Contract>> SearchAsync(
        ContractSearchCriteria criteria,
        CancellationToken cancellationToken = default);
}
