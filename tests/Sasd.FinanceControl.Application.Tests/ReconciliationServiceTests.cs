using Sasd.FinanceControl.Application.Banking;
using Sasd.FinanceControl.Application.Contracts;
using Sasd.FinanceControl.Application.Invoices;
using Sasd.FinanceControl.Application.Reconciliation;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Application.Tests;

public sealed class ReconciliationServiceTests
{
    [Fact]
    public async Task AllocateInvoicePaymentAsync_DerivesPartiallyPaidThenPaid()
    {
        var supplier = Supplier.Create("SUP-000001", "Telekom", "Telekommunikation");
        var invoice = Invoice.Create(
            "INV-000001",
            supplier.Id,
            "R-4711",
            new DateOnly(2026, 8, 1),
            new DateOnly(2026, 8, 20),
            null,
            null,
            InvoiceStatus.Open,
            "EUR",
            null,
            [InvoiceLine.Create(1, "Telefon", 1m, "Monat", 100m, 19m)]);
        var transaction1 = CreateTransaction(1, -50m);
        var transaction2 = CreateTransaction(2, -69m);
        var reconciliation = new MemoryReconciliationRepository();
        var service = CreateService(supplier, invoice, [transaction1, transaction2], reconciliation);

        var first = await service.AllocateInvoicePaymentAsync(new AllocateInvoicePaymentRequest(invoice.Id, 1, 50m, null));
        var second = await service.AllocateInvoicePaymentAsync(new AllocateInvoicePaymentRequest(invoice.Id, 2, 69m, null));

        Assert.Equal(InvoicePaymentCoverageStatus.PartiallyPaid, first.CoverageStatus);
        Assert.Equal(69m, first.OutstandingAmount);
        Assert.Equal(InvoicePaymentCoverageStatus.Paid, second.CoverageStatus);
        Assert.Equal(0m, second.OutstandingAmount);
    }

    [Fact]
    public async Task AllocateInvoicePaymentAsync_RejectsAmountBeyondTransactionCapacity()
    {
        var supplier = Supplier.Create("SUP-000001", "Telekom", "Telekommunikation");
        var invoice = Invoice.Create(
            "INV-000001", supplier.Id, null, new DateOnly(2026, 8, 1), null, null, null,
            InvoiceStatus.Open, "EUR", null,
            [InvoiceLine.Create(1, "Leistung", 1m, null, 100m, 19m)]);
        var transaction = CreateTransaction(1, -60m);
        var reconciliation = new MemoryReconciliationRepository();
        var service = CreateService(supplier, invoice, [transaction], reconciliation);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AllocateInvoicePaymentAsync(new AllocateInvoicePaymentRequest(invoice.Id, 1, 70m, null)));
    }

    [Fact]
    public async Task AllocateInvoiceLineCostAsync_SupportsProjectAndCostCenterOnSameAllocation()
    {
        var supplier = Supplier.Create("SUP-000001", "Hetzner", "Hosting");
        var invoice = Invoice.Create(
            "INV-000001", supplier.Id, null, new DateOnly(2026, 8, 1), null, null, null,
            InvoiceStatus.Open, "EUR", null,
            [InvoiceLine.Create(1, "Server", 1m, null, 100m, 19m)]);
        var project = FinanceProject.Create("PRJ-000001", "Finance Control", null, null, null);
        var costCenter = CostCenter.Create("IT", "IT-Infrastruktur", null);
        var projectRepository = new MemoryProjectRepository(project);
        var costCenterRepository = new MemoryCostCenterRepository(costCenter);
        var reconciliation = new MemoryReconciliationRepository();
        var service = CreateService(supplier, invoice, [], reconciliation, projectRepository, costCenterRepository);

        var lines = await service.AllocateInvoiceLineCostAsync(new AllocateInvoiceLineCostRequest(
            invoice.Id,
            invoice.Lines.Single().Id,
            project.Id,
            costCenter.Id,
            60m,
            "60 Prozent"));

        Assert.Equal(60m, lines.Single().AllocatedNetAmount);
        Assert.Equal(40m, lines.Single().RemainingNetAmount);
        Assert.Equal(project.Id, lines.Single().Allocations.Single().ProjectId);
        Assert.Equal(costCenter.Id, lines.Single().Allocations.Single().CostCenterId);
    }

    private static ReconciliationService CreateService(
        Supplier supplier,
        Invoice invoice,
        IReadOnlyList<BankTransaction> transactions,
        MemoryReconciliationRepository reconciliation,
        IProjectRepository? projects = null,
        ICostCenterRepository? costCenters = null)
        => new(
            new MemoryInvoiceRepository(invoice),
            new EmptyContractRepository(),
            new MemoryBankingRepository(transactions),
            new MemorySupplierRepository(supplier),
            projects ?? new MemoryProjectRepository(),
            costCenters ?? new MemoryCostCenterRepository(),
            reconciliation,
            new FixedClock(new DateTimeOffset(2026, 8, 26, 12, 0, 0, TimeSpan.Zero)));

    private static BankTransaction CreateTransaction(int id, decimal amount)
        => BankTransaction.Restore(
            id,
            Guid.NewGuid(),
            new DateOnly(2026, 8, 15),
            null,
            amount,
            "EUR",
            "debit",
            "SEPA LASTSCHRIFT",
            "Telekom",
            null,
            null,
            null,
            null,
            new string((char)('a' + id), 64),
            false,
            new DateTimeOffset(2026, 8, 15, 12, 0, 0, TimeSpan.Zero));

    private sealed class FixedClock(DateTimeOffset utcNow) : IApplicationClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private sealed class MemoryInvoiceRepository(Invoice invoice) : IInvoiceRepository
    {
        public Task<string> ReserveNextInvoiceNumberAsync(CancellationToken cancellationToken = default) => Task.FromResult("INV-000002");
        public Task AddAsync(Invoice value, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(Invoice value, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(id == invoice.Id ? invoice : null);
        public Task<IReadOnlyList<Invoice>> SearchAsync(InvoiceSearchCriteria criteria, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Invoice>>([invoice]);
        public Task<bool> ExternalInvoiceNumberExistsAsync(Guid supplierId, string externalInvoiceNumber, Guid? excludingInvoiceId, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }

    private sealed class MemorySupplierRepository(Supplier supplier) : ISupplierRepository
    {
        public Task<string> ReserveNextSupplierNumberAsync(CancellationToken cancellationToken = default) => Task.FromResult("SUP-000002");
        public Task AddAsync(Supplier value, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(Supplier value, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Supplier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(id == supplier.Id ? supplier : null);
        public Task<IReadOnlyList<Supplier>> SearchAsync(string? searchText, bool includeInactive, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Supplier>>([supplier]);
    }

    private sealed class MemoryBankingRepository(IReadOnlyList<BankTransaction> transactions) : IBankingRepository
    {
        public Task<BankStatement?> GetStatementByFileHashAsync(Guid bankAccountId, string fileSha256, CancellationToken cancellationToken = default) => Task.FromResult<BankStatement?>(null);
        public Task<IReadOnlySet<string>> GetExistingTransactionHashesAsync(IReadOnlyCollection<string> transactionHashes, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlySet<string>>(new HashSet<string>());
        public Task<BankStatementPersistenceResult> ImportAsync(BankStatement statement, IReadOnlyList<BankStatementTransactionImport> rows, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<BankStatementSummary>> SearchStatementsAsync(BankStatementSearchCriteria criteria, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<BankStatementSummary>>([]);
        public Task<BankTransaction?> GetTransactionByIdAsync(int bankTransactionId, CancellationToken cancellationToken = default) => Task.FromResult(transactions.SingleOrDefault(item => item.Id == bankTransactionId));
        public Task<IReadOnlyList<BankTransaction>> SearchTransactionsAsync(BankTransactionSearchCriteria criteria, CancellationToken cancellationToken = default) => Task.FromResult(transactions);
    }

    private sealed class EmptyContractRepository : IContractRepository
    {
        public Task<string> ReserveNextContractNumberAsync(CancellationToken cancellationToken = default) => Task.FromResult("CON-000001");
        public Task AddAsync(Contract contract, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(Contract contract, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Contract?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<Contract?>(null);
        public Task<IReadOnlyList<Contract>> SearchAsync(ContractSearchCriteria criteria, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Contract>>([]);
    }

    private sealed class MemoryProjectRepository : IProjectRepository
    {
        private readonly List<FinanceProject> _items;

        public MemoryProjectRepository(params FinanceProject[] initial)
        {
            _items = [.. initial];
        }
        public Task<string> ReserveNextProjectNumberAsync(CancellationToken cancellationToken = default) => Task.FromResult("PRJ-000002");
        public Task AddAsync(FinanceProject project, CancellationToken cancellationToken = default) { _items.Add(project); return Task.CompletedTask; }
        public Task UpdateAsync(FinanceProject project, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<FinanceProject?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.SingleOrDefault(item => item.Id == id));
        public Task<IReadOnlyList<FinanceProject>> SearchAsync(string? searchText, bool includeInactive, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<FinanceProject>>(_items);
    }

    private sealed class MemoryCostCenterRepository : ICostCenterRepository
    {
        private readonly List<CostCenter> _items;

        public MemoryCostCenterRepository(params CostCenter[] initial)
        {
            _items = [.. initial];
        }
        public Task AddAsync(CostCenter costCenter, CancellationToken cancellationToken = default) { _items.Add(costCenter); return Task.CompletedTask; }
        public Task UpdateAsync(CostCenter costCenter, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<CostCenter?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.SingleOrDefault(item => item.Id == id));
        public Task<IReadOnlyList<CostCenter>> SearchAsync(string? searchText, bool includeInactive, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<CostCenter>>(_items);
        public Task<bool> CodeExistsAsync(string code, Guid? excludingId, CancellationToken cancellationToken = default) => Task.FromResult(_items.Any(item => item.Code.Equals(code, StringComparison.OrdinalIgnoreCase) && item.Id != excludingId));
    }

    private sealed class MemoryReconciliationRepository : IReconciliationRepository
    {
        private readonly List<InvoicePaymentAllocation> _invoicePayments = [];
        private readonly List<ContractPaymentMatch> _contractMatches = [];
        private readonly List<InvoiceLineCostAllocation> _costAllocations = [];

        public Task AddInvoicePaymentAllocationAsync(InvoicePaymentAllocation allocation, CancellationToken cancellationToken = default) { _invoicePayments.Add(allocation); return Task.CompletedTask; }
        public Task UpdateInvoicePaymentAllocationAsync(InvoicePaymentAllocation allocation, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<InvoicePaymentAllocation?> GetInvoicePaymentAllocationAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_invoicePayments.SingleOrDefault(item => item.Id == id));
        public Task<IReadOnlyList<InvoicePaymentAllocation>> GetInvoicePaymentAllocationsAsync(Guid invoiceId, bool includeVoided, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<InvoicePaymentAllocation>>(_invoicePayments.Where(item => item.InvoiceId == invoiceId && (includeVoided || !item.IsVoided)).ToArray());
        public Task<decimal> GetActiveInvoiceAllocationTotalForTransactionAsync(int bankTransactionId, CancellationToken cancellationToken = default) => Task.FromResult(_invoicePayments.Where(item => item.BankTransactionId == bankTransactionId && !item.IsVoided).Sum(item => item.Amount));

        public Task AddContractPaymentMatchAsync(ContractPaymentMatch match, CancellationToken cancellationToken = default) { _contractMatches.Add(match); return Task.CompletedTask; }
        public Task UpdateContractPaymentMatchAsync(ContractPaymentMatch match, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<ContractPaymentMatch?> GetContractPaymentMatchAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_contractMatches.SingleOrDefault(item => item.Id == id));
        public Task<IReadOnlyList<ContractPaymentMatch>> GetContractPaymentMatchesAsync(Guid contractId, bool includeVoided, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ContractPaymentMatch>>(_contractMatches.Where(item => item.ContractId == contractId && (includeVoided || !item.IsVoided)).ToArray());
        public Task<bool> ActiveContractMatchExistsAsync(Guid contractId, int bankTransactionId, CancellationToken cancellationToken = default) => Task.FromResult(_contractMatches.Any(item => item.ContractId == contractId && item.BankTransactionId == bankTransactionId && !item.IsVoided));

        public Task AddInvoiceLineCostAllocationAsync(InvoiceLineCostAllocation allocation, CancellationToken cancellationToken = default) { _costAllocations.Add(allocation); return Task.CompletedTask; }
        public Task UpdateInvoiceLineCostAllocationAsync(InvoiceLineCostAllocation allocation, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<InvoiceLineCostAllocation?> GetInvoiceLineCostAllocationAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_costAllocations.SingleOrDefault(item => item.Id == id));
        public Task<IReadOnlyList<InvoiceLineCostAllocation>> GetInvoiceLineCostAllocationsAsync(Guid invoiceLineId, bool includeVoided, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<InvoiceLineCostAllocation>>(_costAllocations.Where(item => item.InvoiceLineId == invoiceLineId && (includeVoided || !item.IsVoided)).ToArray());
    }
}
