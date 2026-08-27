using Sasd.FinanceControl.Application.Banking;
using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Contracts;
using Sasd.FinanceControl.Application.Invoices;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Reconciliation;

/// <summary>
/// Coordinates Milestone 8 payment reconciliation, contract payment matching,
/// projects/cost centres and invoice-line cost allocation.
/// </summary>
public sealed class ReconciliationService
{
    private readonly IInvoiceRepository _invoices;
    private readonly IContractRepository _contracts;
    private readonly IBankingRepository _banking;
    private readonly ISupplierRepository _suppliers;
    private readonly IProjectRepository _projects;
    private readonly ICostCenterRepository _costCenters;
    private readonly IReconciliationRepository _reconciliation;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the reconciliation application service.</summary>
    public ReconciliationService(
        IInvoiceRepository invoices,
        IContractRepository contracts,
        IBankingRepository banking,
        ISupplierRepository suppliers,
        IProjectRepository projects,
        ICostCenterRepository costCenters,
        IReconciliationRepository reconciliation,
        IApplicationClock clock)
    {
        _invoices = invoices;
        _contracts = contracts;
        _banking = banking;
        _suppliers = suppliers;
        _projects = projects;
        _costCenters = costCenters;
        _reconciliation = reconciliation;
        _clock = clock;
    }

    /// <summary>Creates a project with a stable SASD project number.</summary>
    public async Task<ProjectListItem> CreateProjectAsync(CreateProjectRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var number = await _projects.ReserveNextProjectNumberAsync(cancellationToken).ConfigureAwait(false);
        var project = FinanceProject.Create(number, request.Name, request.Description, request.StartDate, request.EndDate);
        await _projects.AddAsync(project, cancellationToken).ConfigureAwait(false);
        return ToProjectItem(project);
    }

    /// <summary>Updates editable project metadata.</summary>
    public async Task<ProjectListItem> UpdateProjectAsync(UpdateProjectRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var project = await RequireProjectAsync(request.Id, cancellationToken).ConfigureAwait(false);
        project.Update(request.Name, request.Description, request.StartDate, request.EndDate);
        await _projects.UpdateAsync(project, cancellationToken).ConfigureAwait(false);
        return ToProjectItem(project);
    }

    /// <summary>Activates or deactivates a project without deleting history.</summary>
    public async Task<ProjectListItem> SetProjectActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        var project = await RequireProjectAsync(id, cancellationToken).ConfigureAwait(false);
        project.SetActive(isActive);
        await _projects.UpdateAsync(project, cancellationToken).ConfigureAwait(false);
        return ToProjectItem(project);
    }

    /// <summary>Searches projects.</summary>
    public async Task<IReadOnlyList<ProjectListItem>> SearchProjectsAsync(string? searchText, bool includeInactive, CancellationToken cancellationToken = default)
        => (await _projects.SearchAsync(searchText, includeInactive, cancellationToken).ConfigureAwait(false))
            .Select(ToProjectItem)
            .ToArray();

    /// <summary>Creates a cost centre with a caller-supplied stable code.</summary>
    public async Task<CostCenterListItem> CreateCostCenterAsync(CreateCostCenterRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _costCenters.CodeExistsAsync(code, null, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException("Diese Kostenstellenkennung ist bereits vorhanden.");
        }

        var costCenter = CostCenter.Create(code, request.Name, request.Description);
        await _costCenters.AddAsync(costCenter, cancellationToken).ConfigureAwait(false);
        return ToCostCenterItem(costCenter);
    }

    /// <summary>Updates a cost centre while keeping its code stable.</summary>
    public async Task<CostCenterListItem> UpdateCostCenterAsync(UpdateCostCenterRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var costCenter = await RequireCostCenterAsync(request.Id, cancellationToken).ConfigureAwait(false);
        costCenter.Update(request.Name, request.Description);
        await _costCenters.UpdateAsync(costCenter, cancellationToken).ConfigureAwait(false);
        return ToCostCenterItem(costCenter);
    }

    /// <summary>Activates or deactivates a cost centre without deleting history.</summary>
    public async Task<CostCenterListItem> SetCostCenterActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        var costCenter = await RequireCostCenterAsync(id, cancellationToken).ConfigureAwait(false);
        costCenter.SetActive(isActive);
        await _costCenters.UpdateAsync(costCenter, cancellationToken).ConfigureAwait(false);
        return ToCostCenterItem(costCenter);
    }

    /// <summary>Searches cost centres.</summary>
    public async Task<IReadOnlyList<CostCenterListItem>> SearchCostCentersAsync(string? searchText, bool includeInactive, CancellationToken cancellationToken = default)
        => (await _costCenters.SearchAsync(searchText, includeInactive, cancellationToken).ConfigureAwait(false))
            .Select(ToCostCenterItem)
            .ToArray();

    /// <summary>Builds derived payment coverage for one invoice.</summary>
    public async Task<InvoicePaymentSummary> GetInvoicePaymentSummaryAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        var invoice = await RequireInvoiceAsync(invoiceId, cancellationToken).ConfigureAwait(false);
        var supplier = await _suppliers.GetByIdAsync(invoice.SupplierId, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Der Rechnungs-Lieferant wurde nicht gefunden.");
        var allocations = await _reconciliation.GetInvoicePaymentAllocationsAsync(invoice.Id, includeVoided: true, cancellationToken).ConfigureAwait(false);
        var items = new List<InvoicePaymentAllocationItem>(allocations.Count);

        foreach (var allocation in allocations.OrderBy(item => item.CreatedAtUtc))
        {
            var transaction = await _banking.GetTransactionByIdAsync(allocation.BankTransactionId, cancellationToken).ConfigureAwait(false);
            if (transaction is null)
            {
                continue;
            }

            items.Add(ToInvoicePaymentAllocationItem(allocation, transaction));
        }

        var paid = RoundMoney(allocations.Where(item => !item.IsVoided).Sum(item => item.Amount));
        var outstanding = Math.Max(0m, RoundMoney(invoice.GrossAmount - paid));
        var coverage = paid <= 0m
            ? InvoicePaymentCoverageStatus.Open
            : outstanding > 0m
                ? InvoicePaymentCoverageStatus.PartiallyPaid
                : InvoicePaymentCoverageStatus.Paid;

        return new InvoicePaymentSummary(
            invoice.Id,
            invoice.InvoiceNumber,
            $"{supplier.SupplierNumber} – {supplier.SupplierName}",
            invoice.ExternalInvoiceNumber,
            invoice.InvoiceDate,
            invoice.DueDate,
            invoice.Status,
            invoice.CurrencyCode,
            invoice.GrossAmount,
            paid,
            outstanding,
            coverage,
            items);
    }

    /// <summary>Searches invoices and adds derived payment coverage.</summary>
    public async Task<IReadOnlyList<InvoicePaymentSummary>> SearchInvoicePaymentSummariesAsync(string? searchText, CancellationToken cancellationToken = default)
    {
        var invoices = await _invoices.SearchAsync(new InvoiceSearchCriteria(searchText, null, null, IncludeCancelled: true), cancellationToken).ConfigureAwait(false);
        var result = new List<InvoicePaymentSummary>(invoices.Count);
        foreach (var invoice in invoices)
        {
            result.Add(await GetInvoicePaymentSummaryAsync(invoice.Id, cancellationToken).ConfigureAwait(false));
        }
        return result;
    }

    /// <summary>
    /// Finds debit transactions with remaining capacity that may settle the selected invoice.
    /// </summary>
    public async Task<IReadOnlyList<InvoicePaymentCandidate>> SearchInvoicePaymentCandidatesAsync(
        Guid invoiceId,
        string? searchText,
        CancellationToken cancellationToken = default)
    {
        var invoice = await RequireInvoiceAsync(invoiceId, cancellationToken).ConfigureAwait(false);
        var transactions = await _banking.SearchTransactionsAsync(
            new BankTransactionSearchCriteria(null, null, null, searchText, "debit"),
            cancellationToken).ConfigureAwait(false);
        var result = new List<InvoicePaymentCandidate>();

        foreach (var transaction in transactions.Where(item => !item.IsReversal && item.CurrencyCode == invoice.CurrencyCode))
        {
            var total = await _reconciliation
                .GetActiveInvoiceAllocationTotalForTransactionAsync(transaction.Id, cancellationToken)
                .ConfigureAwait(false);
            var capacity = Math.Abs(transaction.Amount);
            var available = RoundMoney(capacity - total);
            if (available <= 0m)
            {
                continue;
            }

            result.Add(new InvoicePaymentCandidate(
                transaction.Id,
                transaction.BookingDate,
                transaction.CounterpartyName ?? string.Empty,
                transaction.RawDescription,
                transaction.Amount,
                total,
                available,
                transaction.CurrencyCode));
        }

        return result;
    }

    /// <summary>Allocates part or all of one bank transaction to an invoice.</summary>
    public async Task<InvoicePaymentSummary> AllocateInvoicePaymentAsync(AllocateInvoicePaymentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var invoice = await RequireInvoiceAsync(request.InvoiceId, cancellationToken).ConfigureAwait(false);
        if (invoice.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled)
        {
            throw new InvalidOperationException("Nur offene oder in Klärung befindliche Rechnungen können Zahlungen erhalten.");
        }

        var transaction = await _banking.GetTransactionByIdAsync(request.BankTransactionId, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Die ausgewählte Banktransaktion wurde nicht gefunden.");
        ValidatePaymentTransaction(transaction, invoice.CurrencyCode);

        var summary = await GetInvoicePaymentSummaryAsync(invoice.Id, cancellationToken).ConfigureAwait(false);
        var amount = RoundMoney(request.Amount);
        if (amount <= 0m || amount > summary.OutstandingAmount)
        {
            throw new InvalidOperationException("Der Zuordnungsbetrag muss positiv sein und darf den offenen Rechnungsbetrag nicht überschreiten.");
        }

        var alreadyAllocated = await _reconciliation
            .GetActiveInvoiceAllocationTotalForTransactionAsync(transaction.Id, cancellationToken)
            .ConfigureAwait(false);
        var available = RoundMoney(Math.Abs(transaction.Amount) - alreadyAllocated);
        if (amount > available)
        {
            throw new InvalidOperationException("Der Zuordnungsbetrag überschreitet den noch verfügbaren Betrag der Banktransaktion.");
        }

        var allocation = InvoicePaymentAllocation.Create(invoice.Id, transaction.Id, amount, request.Note, _clock.UtcNow);
        await _reconciliation.AddInvoicePaymentAllocationAsync(allocation, cancellationToken).ConfigureAwait(false);
        return await GetInvoicePaymentSummaryAsync(invoice.Id, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Voids an invoice payment allocation while retaining history.</summary>
    public async Task<InvoicePaymentSummary> VoidInvoicePaymentAllocationAsync(Guid invoiceId, VoidAllocationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var allocation = await _reconciliation.GetInvoicePaymentAllocationAsync(request.AllocationId, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Die Zahlungszuordnung wurde nicht gefunden.");
        if (allocation.InvoiceId != invoiceId)
        {
            throw new InvalidOperationException("Die Zahlungszuordnung gehört nicht zur ausgewählten Rechnung.");
        }

        allocation.Void(_clock.UtcNow, request.Reason);
        await _reconciliation.UpdateInvoicePaymentAllocationAsync(allocation, cancellationToken).ConfigureAwait(false);
        return await GetInvoicePaymentSummaryAsync(invoiceId, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Builds a contract with the actual bank transactions matched to it.</summary>
    public async Task<ContractPaymentSummary> GetContractPaymentSummaryAsync(Guid contractId, CancellationToken cancellationToken = default)
    {
        var contract = await RequireContractAsync(contractId, cancellationToken).ConfigureAwait(false);
        var supplier = await _suppliers.GetByIdAsync(contract.SupplierId, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Der Vertrags-Lieferant wurde nicht gefunden.");
        var matches = await _reconciliation.GetContractPaymentMatchesAsync(contract.Id, includeVoided: true, cancellationToken).ConfigureAwait(false);
        var items = new List<ContractPaymentMatchItem>(matches.Count);
        foreach (var match in matches.OrderBy(item => item.CreatedAtUtc))
        {
            var transaction = await _banking.GetTransactionByIdAsync(match.BankTransactionId, cancellationToken).ConfigureAwait(false);
            if (transaction is null) continue;
            items.Add(ToContractPaymentMatchItem(match, transaction));
        }

        return new ContractPaymentSummary(
            contract.Id,
            contract.ContractNumber,
            $"{supplier.SupplierNumber} – {supplier.SupplierName}",
            contract.Title,
            contract.Status,
            contract.ExpectedAmount,
            contract.CurrencyCode,
            contract.PaymentFrequency,
            items);
    }

    /// <summary>Searches contracts with their actual payment matches.</summary>
    public async Task<IReadOnlyList<ContractPaymentSummary>> SearchContractPaymentSummariesAsync(string? searchText, CancellationToken cancellationToken = default)
    {
        var contracts = await _contracts.SearchAsync(new ContractSearchCriteria(searchText, null, null, IncludeEnded: true), cancellationToken).ConfigureAwait(false);
        var result = new List<ContractPaymentSummary>(contracts.Count);
        foreach (var contract in contracts)
        {
            result.Add(await GetContractPaymentSummaryAsync(contract.Id, cancellationToken).ConfigureAwait(false));
        }
        return result;
    }

    /// <summary>Returns candidate debit transactions for a contract.</summary>
    public async Task<IReadOnlyList<InvoicePaymentCandidate>> SearchContractPaymentCandidatesAsync(Guid contractId, string? searchText, CancellationToken cancellationToken = default)
    {
        var contract = await RequireContractAsync(contractId, cancellationToken).ConfigureAwait(false);
        var transactions = await _banking.SearchTransactionsAsync(new BankTransactionSearchCriteria(null, null, null, searchText, "debit"), cancellationToken).ConfigureAwait(false);
        return transactions
            .Where(item => !item.IsReversal && item.CurrencyCode == contract.CurrencyCode)
            .Select(item => new InvoicePaymentCandidate(
                item.Id,
                item.BookingDate,
                item.CounterpartyName ?? string.Empty,
                item.RawDescription,
                item.Amount,
                0m,
                Math.Abs(item.Amount),
                item.CurrencyCode))
            .ToArray();
    }

    /// <summary>Matches an actual bank transaction to a contract.</summary>
    public async Task<ContractPaymentSummary> MatchContractPaymentAsync(MatchContractPaymentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var contract = await RequireContractAsync(request.ContractId, cancellationToken).ConfigureAwait(false);
        var transaction = await _banking.GetTransactionByIdAsync(request.BankTransactionId, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Die ausgewählte Banktransaktion wurde nicht gefunden.");
        ValidatePaymentTransaction(transaction, contract.CurrencyCode);
        if (await _reconciliation.ActiveContractMatchExistsAsync(contract.Id, transaction.Id, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException("Diese Banktransaktion ist bereits mit dem Vertrag verknüpft.");
        }

        var match = ContractPaymentMatch.Create(contract.Id, transaction.Id, request.Note, _clock.UtcNow);
        await _reconciliation.AddContractPaymentMatchAsync(match, cancellationToken).ConfigureAwait(false);
        return await GetContractPaymentSummaryAsync(contract.Id, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Voids a contract payment match while retaining history.</summary>
    public async Task<ContractPaymentSummary> VoidContractPaymentMatchAsync(Guid contractId, VoidAllocationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var match = await _reconciliation.GetContractPaymentMatchAsync(request.AllocationId, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Die Vertrags-Zahlungsverknüpfung wurde nicht gefunden.");
        if (match.ContractId != contractId) throw new InvalidOperationException("Die Verknüpfung gehört nicht zum ausgewählten Vertrag.");
        match.Void(_clock.UtcNow, request.Reason);
        await _reconciliation.UpdateContractPaymentMatchAsync(match, cancellationToken).ConfigureAwait(false);
        return await GetContractPaymentSummaryAsync(contractId, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Gets cost-allocation state for all lines of an invoice.</summary>
    public async Task<IReadOnlyList<InvoiceLineCostSummary>> GetInvoiceLineCostSummariesAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        var invoice = await RequireInvoiceAsync(invoiceId, cancellationToken).ConfigureAwait(false);
        var result = new List<InvoiceLineCostSummary>(invoice.Lines.Count);
        foreach (var line in invoice.Lines.OrderBy(item => item.Position))
        {
            var allocations = await _reconciliation.GetInvoiceLineCostAllocationsAsync(line.Id, includeVoided: true, cancellationToken).ConfigureAwait(false);
            var items = new List<InvoiceLineCostAllocationItem>(allocations.Count);
            foreach (var allocation in allocations.OrderBy(item => item.CreatedAtUtc))
            {
                FinanceProject? project = null;
                CostCenter? costCenter = null;
                if (allocation.ProjectId is Guid projectId) project = await _projects.GetByIdAsync(projectId, cancellationToken).ConfigureAwait(false);
                if (allocation.CostCenterId is Guid costCenterId) costCenter = await _costCenters.GetByIdAsync(costCenterId, cancellationToken).ConfigureAwait(false);
                items.Add(new InvoiceLineCostAllocationItem(
                    allocation.Id,
                    allocation.InvoiceLineId,
                    allocation.ProjectId,
                    project is null ? null : $"{project.ProjectNumber} – {project.Name}",
                    allocation.CostCenterId,
                    costCenter is null ? null : $"{costCenter.Code} – {costCenter.Name}",
                    allocation.NetAmount,
                    allocation.Note,
                    allocation.IsVoided,
                    allocation.CreatedAtUtc,
                    allocation.VoidedAtUtc,
                    allocation.VoidReason));
            }

            var allocated = RoundMoney(allocations.Where(item => !item.IsVoided).Sum(item => item.NetAmount));
            result.Add(new InvoiceLineCostSummary(
                invoice.Id,
                invoice.InvoiceNumber,
                line.Id,
                line.Position,
                line.Description,
                line.NetAmount,
                allocated,
                RoundMoney(line.NetAmount - allocated),
                invoice.CurrencyCode,
                items));
        }
        return result;
    }

    /// <summary>Allocates a line's net cost to a project and/or cost centre.</summary>
    public async Task<IReadOnlyList<InvoiceLineCostSummary>> AllocateInvoiceLineCostAsync(AllocateInvoiceLineCostRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var invoice = await RequireInvoiceAsync(request.InvoiceId, cancellationToken).ConfigureAwait(false);
        var line = invoice.Lines.SingleOrDefault(item => item.Id == request.InvoiceLineId)
            ?? throw new MasterDataNotFoundException("Die ausgewählte Rechnungsposition wurde nicht gefunden.");

        if (request.ProjectId is null && request.CostCenterId is null)
        {
            throw new InvalidOperationException("Bitte mindestens ein Projekt oder eine Kostenstelle auswählen.");
        }

        if (request.ProjectId is Guid projectId)
        {
            var project = await RequireProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
            if (!project.IsActive) throw new InvalidOperationException("Ein deaktiviertes Projekt kann nicht neu zugeordnet werden.");
        }
        if (request.CostCenterId is Guid costCenterId)
        {
            var costCenter = await RequireCostCenterAsync(costCenterId, cancellationToken).ConfigureAwait(false);
            if (!costCenter.IsActive) throw new InvalidOperationException("Eine deaktivierte Kostenstelle kann nicht neu zugeordnet werden.");
        }

        var summaries = await GetInvoiceLineCostSummariesAsync(invoice.Id, cancellationToken).ConfigureAwait(false);
        var summary = summaries.Single(item => item.InvoiceLineId == line.Id);
        var amount = RoundMoney(request.NetAmount);
        if (amount == 0m || Math.Sign(amount) != Math.Sign(line.NetAmount))
        {
            throw new InvalidOperationException("Der Allokationsbetrag muss dasselbe Vorzeichen wie der Nettobetrag der Rechnungsposition haben.");
        }
        if (Math.Abs(amount) > Math.Abs(summary.RemainingNetAmount))
        {
            throw new InvalidOperationException("Der Allokationsbetrag überschreitet den noch nicht zugeordneten Nettobetrag der Rechnungsposition.");
        }

        var allocation = InvoiceLineCostAllocation.Create(
            line.Id,
            request.ProjectId,
            request.CostCenterId,
            amount,
            request.Note,
            _clock.UtcNow);
        await _reconciliation.AddInvoiceLineCostAllocationAsync(allocation, cancellationToken).ConfigureAwait(false);
        return await GetInvoiceLineCostSummariesAsync(invoice.Id, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Voids one cost allocation while retaining history.</summary>
    public async Task<IReadOnlyList<InvoiceLineCostSummary>> VoidInvoiceLineCostAllocationAsync(Guid invoiceId, VoidAllocationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var allocation = await _reconciliation.GetInvoiceLineCostAllocationAsync(request.AllocationId, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Die Kostenallokation wurde nicht gefunden.");
        var invoice = await RequireInvoiceAsync(invoiceId, cancellationToken).ConfigureAwait(false);
        if (!invoice.Lines.Any(item => item.Id == allocation.InvoiceLineId))
        {
            throw new InvalidOperationException("Die Kostenallokation gehört nicht zur ausgewählten Rechnung.");
        }

        allocation.Void(_clock.UtcNow, request.Reason);
        await _reconciliation.UpdateInvoiceLineCostAllocationAsync(allocation, cancellationToken).ConfigureAwait(false);
        return await GetInvoiceLineCostSummariesAsync(invoiceId, cancellationToken).ConfigureAwait(false);
    }

    private async Task<Invoice> RequireInvoiceAsync(Guid id, CancellationToken cancellationToken)
        => await _invoices.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Die Rechnung wurde nicht gefunden.");

    private async Task<Contract> RequireContractAsync(Guid id, CancellationToken cancellationToken)
        => await _contracts.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Der Vertrag wurde nicht gefunden.");

    private async Task<FinanceProject> RequireProjectAsync(Guid id, CancellationToken cancellationToken)
        => await _projects.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Das Projekt wurde nicht gefunden.");

    private async Task<CostCenter> RequireCostCenterAsync(Guid id, CancellationToken cancellationToken)
        => await _costCenters.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Die Kostenstelle wurde nicht gefunden.");

    private static void ValidatePaymentTransaction(BankTransaction transaction, string currencyCode)
    {
        if (transaction.IsReversal) throw new InvalidOperationException("Stornobuchungen können nicht als reguläre Zahlung zugeordnet werden.");
        if (transaction.Direction != "debit" || transaction.Amount >= 0m) throw new InvalidOperationException("Für Eingangsrechnungen und Verträge werden reguläre Soll-Buchungen erwartet.");
        if (!string.Equals(transaction.CurrencyCode, currencyCode, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Die Währung der Banktransaktion passt nicht zur Rechnung bzw. zum Vertrag.");
    }

    private static InvoicePaymentAllocationItem ToInvoicePaymentAllocationItem(InvoicePaymentAllocation allocation, BankTransaction transaction)
        => new(
            allocation.Id,
            transaction.Id,
            transaction.BookingDate,
            transaction.CounterpartyName ?? string.Empty,
            transaction.RawDescription,
            transaction.Amount,
            allocation.Amount,
            transaction.CurrencyCode,
            allocation.Note,
            allocation.IsVoided,
            allocation.CreatedAtUtc,
            allocation.VoidedAtUtc,
            allocation.VoidReason);

    private static ContractPaymentMatchItem ToContractPaymentMatchItem(ContractPaymentMatch match, BankTransaction transaction)
        => new(
            match.Id,
            transaction.Id,
            transaction.BookingDate,
            transaction.Amount,
            transaction.CurrencyCode,
            transaction.CounterpartyName ?? string.Empty,
            transaction.RawDescription,
            match.Note,
            match.IsVoided,
            match.CreatedAtUtc,
            match.VoidedAtUtc,
            match.VoidReason);

    private static ProjectListItem ToProjectItem(FinanceProject project)
        => new(project.Id, project.ProjectNumber, project.Name, project.Description, project.StartDate, project.EndDate, project.IsActive);

    private static CostCenterListItem ToCostCenterItem(CostCenter costCenter)
        => new(costCenter.Id, costCenter.Code, costCenter.Name, costCenter.Description, costCenter.IsActive);

    private static decimal RoundMoney(decimal value)
        => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
