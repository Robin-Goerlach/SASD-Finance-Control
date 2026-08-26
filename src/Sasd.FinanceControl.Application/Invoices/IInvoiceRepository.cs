using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Invoices;

/// <summary>Persistence boundary for incoming invoices and their line items.</summary>
public interface IInvoiceRepository
{
    /// <summary>Atomically reserves the next human-readable SASD invoice number.</summary>
    Task<string> ReserveNextInvoiceNumberAsync(CancellationToken cancellationToken = default);

    /// <summary>Persists a new invoice and all line items.</summary>
    Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default);

    /// <summary>Persists changes to an invoice and synchronizes its line items.</summary>
    Task UpdateAsync(Invoice invoice, CancellationToken cancellationToken = default);

    /// <summary>Gets one invoice including all line items.</summary>
    Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Searches invoice headers and restores their line items.</summary>
    Task<IReadOnlyList<Invoice>> SearchAsync(
        InvoiceSearchCriteria criteria,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether a supplier already uses the supplied external invoice number.
    /// </summary>
    Task<bool> ExternalInvoiceNumberExistsAsync(
        Guid supplierId,
        string externalInvoiceNumber,
        Guid? excludingInvoiceId,
        CancellationToken cancellationToken = default);
}
