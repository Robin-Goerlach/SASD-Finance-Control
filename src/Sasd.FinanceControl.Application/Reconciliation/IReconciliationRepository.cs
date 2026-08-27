using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Reconciliation;

/// <summary>
/// Persistence boundary for payment reconciliation and invoice-line cost allocations.
/// </summary>
public interface IReconciliationRepository
{
    Task AddInvoicePaymentAllocationAsync(InvoicePaymentAllocation allocation, CancellationToken cancellationToken = default);
    Task UpdateInvoicePaymentAllocationAsync(InvoicePaymentAllocation allocation, CancellationToken cancellationToken = default);
    Task<InvoicePaymentAllocation?> GetInvoicePaymentAllocationAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InvoicePaymentAllocation>> GetInvoicePaymentAllocationsAsync(Guid invoiceId, bool includeVoided, CancellationToken cancellationToken = default);
    Task<decimal> GetActiveInvoiceAllocationTotalForTransactionAsync(int bankTransactionId, CancellationToken cancellationToken = default);

    Task AddContractPaymentMatchAsync(ContractPaymentMatch match, CancellationToken cancellationToken = default);
    Task UpdateContractPaymentMatchAsync(ContractPaymentMatch match, CancellationToken cancellationToken = default);
    Task<ContractPaymentMatch?> GetContractPaymentMatchAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ContractPaymentMatch>> GetContractPaymentMatchesAsync(Guid contractId, bool includeVoided, CancellationToken cancellationToken = default);
    Task<bool> ActiveContractMatchExistsAsync(Guid contractId, int bankTransactionId, CancellationToken cancellationToken = default);

    Task AddInvoiceLineCostAllocationAsync(InvoiceLineCostAllocation allocation, CancellationToken cancellationToken = default);
    Task UpdateInvoiceLineCostAllocationAsync(InvoiceLineCostAllocation allocation, CancellationToken cancellationToken = default);
    Task<InvoiceLineCostAllocation?> GetInvoiceLineCostAllocationAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InvoiceLineCostAllocation>> GetInvoiceLineCostAllocationsAsync(Guid invoiceLineId, bool includeVoided, CancellationToken cancellationToken = default);
}
