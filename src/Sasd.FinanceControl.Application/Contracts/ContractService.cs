using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Contracts;

/// <summary>
/// Coordinates contract and subscription use cases independently from WinForms
/// and concrete SQLite persistence.
/// </summary>
public sealed class ContractService
{
    private readonly IContractRepository _contracts;
    private readonly ISupplierRepository _suppliers;
    private readonly IDocumentRepository _documents;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the application service.</summary>
    public ContractService(
        IContractRepository contracts,
        ISupplierRepository suppliers,
        IDocumentRepository documents,
        IApplicationClock clock)
    {
        _contracts = contracts;
        _suppliers = suppliers;
        _documents = documents;
        _clock = clock;
    }

    /// <summary>Creates a contract for an active supplier.</summary>
    public async Task<ContractDetails> CreateAsync(
        CreateContractRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await RequireSupplierAsync(request.SupplierId, requireActive: true, cancellationToken).ConfigureAwait(false);

        var number = await _contracts
            .ReserveNextContractNumberAsync(cancellationToken)
            .ConfigureAwait(false);

        var contract = Contract.Create(
            number,
            request.SupplierId,
            request.Title,
            request.ContractType,
            request.ExternalContractNumber,
            request.Status,
            request.StartDate,
            request.EndDate,
            request.NextCancellationDeadline,
            request.NoticePeriodDays,
            request.AutoRenewal,
            request.RenewalPeriodMonths,
            request.ExpectedAmount,
            request.CurrencyCode,
            request.PaymentFrequency,
            request.FirstExpectedPaymentDate,
            request.Notes);

        await _contracts.AddAsync(contract, cancellationToken).ConfigureAwait(false);
        return await GetAsync(contract.Id, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Updates a contract while protecting historical references to suppliers.
    /// </summary>
    /// <remarks>
    /// If a supplier was deactivated after a contract was created, the existing
    /// relationship remains valid. Changing the contract to a different supplier
    /// requires that new supplier to be active.
    /// </remarks>
    public async Task<ContractDetails> UpdateAsync(
        UpdateContractRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var contract = await RequireContractAsync(request.Id, cancellationToken).ConfigureAwait(false);
        var supplierChanged = contract.SupplierId != request.SupplierId;
        await RequireSupplierAsync(
            request.SupplierId,
            requireActive: supplierChanged,
            cancellationToken).ConfigureAwait(false);

        contract.Update(
            request.SupplierId,
            request.Title,
            request.ContractType,
            request.ExternalContractNumber,
            request.Status,
            request.StartDate,
            request.EndDate,
            request.NextCancellationDeadline,
            request.NoticePeriodDays,
            request.AutoRenewal,
            request.RenewalPeriodMonths,
            request.ExpectedAmount,
            request.CurrencyCode,
            request.PaymentFrequency,
            request.FirstExpectedPaymentDate,
            request.Notes);

        await _contracts.UpdateAsync(contract, cancellationToken).ConfigureAwait(false);
        return await GetAsync(contract.Id, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Gets one contract with supplier and linked-document information.</summary>
    public async Task<ContractDetails> GetAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var contract = await RequireContractAsync(id, cancellationToken).ConfigureAwait(false);
        var supplier = await RequireSupplierAsync(contract.SupplierId, requireActive: false, cancellationToken)
            .ConfigureAwait(false);

        var links = await _documents
            .GetLinksByTargetAsync(DocumentLinkTargetType.Contract, contract.Id, cancellationToken)
            .ConfigureAwait(false);
        var documentItems = new List<ContractDocumentItem>(links.Count);

        foreach (var link in links)
        {
            var document = await _documents.GetByIdAsync(link.DocumentId, cancellationToken).ConfigureAwait(false);
            if (document is null)
            {
                // Foreign keys should prevent this situation. If an old/corrupt
                // database violates the expectation, fail softly in the detail
                // projection rather than making the complete contract unusable.
                continue;
            }

            documentItems.Add(new ContractDocumentItem(
                document.Id,
                document.DocumentType,
                document.OriginalFileName,
                document.DocumentDate,
                document.Sha256Hash));
        }

        return ToDetails(contract, supplier, documentItems);
    }

    /// <summary>Searches contracts and resolves their supplier display names.</summary>
    public async Task<IReadOnlyList<ContractListItem>> SearchAsync(
        ContractSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        var contracts = await _contracts.SearchAsync(criteria, cancellationToken).ConfigureAwait(false);
        var result = new List<ContractListItem>(contracts.Count);
        var supplierCache = new Dictionary<Guid, Supplier>();

        foreach (var contract in contracts)
        {
            if (!supplierCache.TryGetValue(contract.SupplierId, out var supplier))
            {
                supplier = await RequireSupplierAsync(contract.SupplierId, requireActive: false, cancellationToken)
                    .ConfigureAwait(false);
                supplierCache.Add(contract.SupplierId, supplier);
            }

            result.Add(new ContractListItem(
                contract.Id,
                contract.ContractNumber,
                contract.SupplierId,
                supplier.SupplierNumber,
                supplier.SupplierName,
                contract.Title,
                contract.ContractType,
                contract.ExternalContractNumber,
                contract.Status,
                contract.StartDate,
                contract.EndDate,
                contract.NextCancellationDeadline,
                contract.ExpectedAmount,
                contract.CurrencyCode,
                contract.PaymentFrequency));
        }

        return result;
    }

    /// <summary>
    /// Calculates expected payments without mutating or persisting actual cash
    /// movement data.
    /// </summary>
    public async Task<IReadOnlyList<ContractPaymentProjectionItem>> ProjectExpectedPaymentsAsync(
        Guid contractId,
        DateOnly fromInclusive,
        DateOnly throughInclusive,
        CancellationToken cancellationToken = default)
    {
        var contract = await RequireContractAsync(contractId, cancellationToken).ConfigureAwait(false);
        return contract
            .CalculateExpectedPayments(fromInclusive, throughInclusive)
            .Select(item => new ContractPaymentProjectionItem(
                item.DueDate,
                item.Amount,
                item.CurrencyCode,
                item.SequenceNumber))
            .ToArray();
    }

    /// <summary>Creates an append-only document-to-contract relationship.</summary>
    public async Task<bool> LinkDocumentAsync(
        Guid contractId,
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        _ = await RequireContractAsync(contractId, cancellationToken).ConfigureAwait(false);
        var document = await _documents.GetByIdAsync(documentId, cancellationToken).ConfigureAwait(false)
            ?? throw new DocumentNotFoundException("Das ausgewählte Dokument wurde nicht gefunden.");

        return await _documents.AddLinkIfMissingAsync(
            DocumentLink.Create(
                document.Id,
                DocumentLinkTargetType.Contract,
                contractId,
                _clock.UtcNow),
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<Contract> RequireContractAsync(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A contract id is required.", nameof(id));
        }

        return await _contracts.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Der ausgewählte Vertrag wurde nicht gefunden.");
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
                "Für einen neuen oder neu zugeordneten Vertrag muss ein aktiver Lieferant ausgewählt werden.");
        }

        return supplier;
    }

    private static ContractDetails ToDetails(
        Contract contract,
        Supplier supplier,
        IReadOnlyList<ContractDocumentItem> documents)
        => new(
            contract.Id,
            contract.ContractNumber,
            contract.SupplierId,
            supplier.SupplierNumber,
            supplier.SupplierName,
            contract.Title,
            contract.ContractType,
            contract.ExternalContractNumber,
            contract.Status,
            contract.StartDate,
            contract.EndDate,
            contract.NextCancellationDeadline,
            contract.NoticePeriodDays,
            contract.AutoRenewal,
            contract.RenewalPeriodMonths,
            contract.ExpectedAmount,
            contract.CurrencyCode,
            contract.PaymentFrequency,
            contract.FirstExpectedPaymentDate,
            contract.Notes,
            documents);
}
