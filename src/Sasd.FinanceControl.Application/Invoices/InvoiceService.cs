using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Invoices;

/// <summary>
/// Coordinates incoming-invoice use cases independently from WinForms and
/// concrete SQLite persistence.
/// </summary>
public sealed class InvoiceService
{
    private readonly IInvoiceRepository _invoices;
    private readonly ISupplierRepository _suppliers;
    private readonly IDocumentRepository _documents;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the application service.</summary>
    public InvoiceService(
        IInvoiceRepository invoices,
        ISupplierRepository suppliers,
        IDocumentRepository documents,
        IApplicationClock clock)
    {
        _invoices = invoices;
        _suppliers = suppliers;
        _documents = documents;
        _clock = clock;
    }

    /// <summary>Creates an invoice for an active supplier.</summary>
    public async Task<InvoiceDetails> CreateAsync(
        CreateInvoiceRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await RequireSupplierAsync(request.SupplierId, requireActive: true, cancellationToken: cancellationToken).ConfigureAwait(false);
        await EnsureExternalNumberAvailableAsync(
            request.SupplierId,
            request.ExternalInvoiceNumber,
            excludingInvoiceId: null,
            cancellationToken).ConfigureAwait(false);

        var invoiceNumber = await _invoices
            .ReserveNextInvoiceNumberAsync(cancellationToken)
            .ConfigureAwait(false);
        var lines = BuildNewLines(request.Lines);
        var invoice = Invoice.Create(
            invoiceNumber,
            request.SupplierId,
            request.ExternalInvoiceNumber,
            request.InvoiceDate,
            request.DueDate,
            request.ServicePeriodFrom,
            request.ServicePeriodTo,
            request.Status,
            request.CurrencyCode,
            request.Notes,
            lines);

        await _invoices.AddAsync(invoice, cancellationToken).ConfigureAwait(false);
        return await GetAsync(invoice.Id, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Updates an invoice while preserving line identifiers whenever an existing
    /// line is edited. Those stable identifiers are needed by future project/
    /// cost-centre allocations.
    /// </summary>
    public async Task<InvoiceDetails> UpdateAsync(
        UpdateInvoiceRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var invoice = await RequireInvoiceAsync(request.Id, cancellationToken).ConfigureAwait(false);
        var supplierChanged = invoice.SupplierId != request.SupplierId;
        await RequireSupplierAsync(request.SupplierId, requireActive: supplierChanged, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        await EnsureExternalNumberAvailableAsync(
            request.SupplierId,
            request.ExternalInvoiceNumber,
            invoice.Id,
            cancellationToken).ConfigureAwait(false);

        var lines = BuildUpdatedLines(invoice, request.Lines);
        invoice.Update(
            request.SupplierId,
            request.ExternalInvoiceNumber,
            request.InvoiceDate,
            request.DueDate,
            request.ServicePeriodFrom,
            request.ServicePeriodTo,
            request.Status,
            request.CurrencyCode,
            request.Notes,
            lines);

        await _invoices.UpdateAsync(invoice, cancellationToken).ConfigureAwait(false);
        return await GetAsync(invoice.Id, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Gets one invoice with supplier and linked-document information.</summary>
    public async Task<InvoiceDetails> GetAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var invoice = await RequireInvoiceAsync(id, cancellationToken).ConfigureAwait(false);
        var supplier = await RequireSupplierAsync(invoice.SupplierId, requireActive: false, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var links = await _documents
            .GetLinksByTargetAsync(DocumentLinkTargetType.Invoice, invoice.Id, cancellationToken)
            .ConfigureAwait(false);
        var documents = new List<InvoiceDocumentItem>(links.Count);
        foreach (var link in links)
        {
            var document = await _documents.GetByIdAsync(link.DocumentId, cancellationToken).ConfigureAwait(false);
            if (document is null)
            {
                continue;
            }

            documents.Add(new InvoiceDocumentItem(
                document.Id,
                document.DocumentType,
                document.OriginalFileName,
                document.DocumentDate,
                document.Sha256Hash));
        }

        return ToDetails(invoice, supplier, documents);
    }

    /// <summary>Searches invoices and resolves supplier names.</summary>
    public async Task<IReadOnlyList<InvoiceListItem>> SearchAsync(
        InvoiceSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        var invoices = await _invoices.SearchAsync(criteria, cancellationToken).ConfigureAwait(false);
        var suppliers = new Dictionary<Guid, Supplier>();
        var result = new List<InvoiceListItem>(invoices.Count);

        foreach (var invoice in invoices)
        {
            if (!suppliers.TryGetValue(invoice.SupplierId, out var supplier))
            {
                supplier = await RequireSupplierAsync(invoice.SupplierId, requireActive: false, cancellationToken: cancellationToken)
                    .ConfigureAwait(false);
                suppliers.Add(invoice.SupplierId, supplier);
            }

            result.Add(new InvoiceListItem(
                invoice.Id,
                invoice.InvoiceNumber,
                invoice.SupplierId,
                supplier.SupplierNumber,
                supplier.SupplierName,
                invoice.ExternalInvoiceNumber,
                invoice.InvoiceDate,
                invoice.DueDate,
                invoice.Status,
                invoice.CurrencyCode,
                invoice.NetAmount,
                invoice.TaxAmount,
                invoice.GrossAmount,
                invoice.Lines.Count));
        }

        return result;
    }

    /// <summary>Creates an append-only relationship between an invoice and an archived document.</summary>
    public async Task<bool> LinkDocumentAsync(
        Guid invoiceId,
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        _ = await RequireInvoiceAsync(invoiceId, cancellationToken).ConfigureAwait(false);
        var document = await _documents.GetByIdAsync(documentId, cancellationToken).ConfigureAwait(false)
            ?? throw new DocumentNotFoundException("Das ausgewählte Dokument wurde nicht gefunden.");

        return await _documents.AddLinkIfMissingAsync(
            DocumentLink.Create(
                document.Id,
                DocumentLinkTargetType.Invoice,
                invoiceId,
                _clock.UtcNow),
            cancellationToken).ConfigureAwait(false);
    }

    private static IReadOnlyList<InvoiceLine> BuildNewLines(IReadOnlyList<InvoiceLineRequest> requests)
    {
        ArgumentNullException.ThrowIfNull(requests);
        var result = new List<InvoiceLine>(requests.Count);
        for (var index = 0; index < requests.Count; index++)
        {
            var request = requests[index];
            if (request.Id is not null)
            {
                throw new ArgumentException("New invoice lines must not already have an identifier.", nameof(requests));
            }

            result.Add(InvoiceLine.Create(
                index + 1,
                request.Description,
                request.Quantity,
                request.Unit,
                request.UnitPriceNet,
                request.TaxRatePercent));
        }

        return result;
    }

    private static IReadOnlyList<InvoiceLine> BuildUpdatedLines(
        Invoice invoice,
        IReadOnlyList<InvoiceLineRequest> requests)
    {
        ArgumentNullException.ThrowIfNull(requests);
        var existingIds = invoice.Lines.Select(line => line.Id).ToHashSet();
        var suppliedIds = requests.Where(request => request.Id.HasValue).Select(request => request.Id!.Value).ToArray();
        if (suppliedIds.Distinct().Count() != suppliedIds.Length)
        {
            throw new ArgumentException("An invoice line cannot occur more than once in the update.", nameof(requests));
        }

        if (suppliedIds.Any(id => !existingIds.Contains(id)))
        {
            throw new ArgumentException(
                "The update contains an invoice-line id that does not belong to this invoice.",
                nameof(requests));
        }

        var result = new List<InvoiceLine>(requests.Count);
        for (var index = 0; index < requests.Count; index++)
        {
            var request = requests[index];
            result.Add(request.Id is Guid id
                ? InvoiceLine.Revise(
                    id,
                    index + 1,
                    request.Description,
                    request.Quantity,
                    request.Unit,
                    request.UnitPriceNet,
                    request.TaxRatePercent)
                : InvoiceLine.Create(
                    index + 1,
                    request.Description,
                    request.Quantity,
                    request.Unit,
                    request.UnitPriceNet,
                    request.TaxRatePercent));
        }

        return result;
    }

    private async Task EnsureExternalNumberAvailableAsync(
        Guid supplierId,
        string? externalInvoiceNumber,
        Guid? excludingInvoiceId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(externalInvoiceNumber))
        {
            return;
        }

        if (await _invoices.ExternalInvoiceNumberExistsAsync(
                supplierId,
                externalInvoiceNumber.Trim(),
                excludingInvoiceId,
                cancellationToken).ConfigureAwait(false))
        {
            throw new DuplicateMasterDataException(
                "Für diesen Lieferanten existiert bereits eine Rechnung mit derselben Rechnungsnummer.");
        }
    }

    private async Task<Invoice> RequireInvoiceAsync(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("An invoice id is required.", nameof(id));
        }

        return await _invoices.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Die ausgewählte Rechnung wurde nicht gefunden.");
    }

    private async Task<Supplier> RequireSupplierAsync(
        Guid supplierId,
        bool requireActive,
        CancellationToken cancellationToken)
    {
        if (supplierId == Guid.Empty)
        {
            throw new ArgumentException("A supplier id is required.", nameof(supplierId));
        }

        var supplier = await _suppliers.GetByIdAsync(supplierId, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Der ausgewählte Lieferant wurde nicht gefunden.");

        if (requireActive && !supplier.IsActive)
        {
            throw new InvalidOperationException(
                "Für eine neue oder neu zugeordnete Rechnung muss ein aktiver Lieferant ausgewählt werden.");
        }

        return supplier;
    }

    private static InvoiceDetails ToDetails(
        Invoice invoice,
        Supplier supplier,
        IReadOnlyList<InvoiceDocumentItem> documents)
        => new(
            invoice.Id,
            invoice.InvoiceNumber,
            invoice.SupplierId,
            supplier.SupplierNumber,
            supplier.SupplierName,
            invoice.ExternalInvoiceNumber,
            invoice.InvoiceDate,
            invoice.DueDate,
            invoice.ServicePeriodFrom,
            invoice.ServicePeriodTo,
            invoice.Status,
            invoice.CurrencyCode,
            invoice.Notes,
            invoice.NetAmount,
            invoice.TaxAmount,
            invoice.GrossAmount,
            invoice.Lines.Select(line => new InvoiceLineDetails(
                line.Id,
                line.Position,
                line.Description,
                line.Quantity,
                line.Unit,
                line.UnitPriceNet,
                line.TaxRatePercent,
                line.NetAmount,
                line.TaxAmount,
                line.GrossAmount)).ToArray(),
            documents);
}
