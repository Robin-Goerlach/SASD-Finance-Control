using Sasd.FinanceControl.Application.Contracts;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Application.Tests;

public sealed class ContractServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 26, 13, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateAsync_ActiveSupplier_ReservesNumberAndPersistsContract()
    {
        var supplier = Supplier.Create("SUP-000001", "Example Hosting GmbH", "Hosting");
        var contracts = new FakeContractRepository();
        var service = CreateService(contracts, new FakeSupplierRepository(supplier));

        var result = await service.CreateAsync(CreateRequest(supplier.Id));

        Assert.NotNull(contracts.Saved);
        Assert.Equal("CON-000001", result.ContractNumber);
        Assert.Equal(supplier.Id, result.SupplierId);
        Assert.Equal("Example Hosting GmbH", result.SupplierName);
    }

    [Fact]
    public async Task CreateAsync_InactiveSupplier_IsRejected()
    {
        var supplier = Supplier.Create("SUP-000001", "Old Provider", "Hosting");
        supplier.Deactivate();
        var contracts = new FakeContractRepository();
        var service = CreateService(contracts, new FakeSupplierRepository(supplier));

        var action = () => service.CreateAsync(CreateRequest(supplier.Id));

        await Assert.ThrowsAsync<InvalidOperationException>(action);
        Assert.Null(contracts.Saved);
    }

    [Fact]
    public async Task UpdateAsync_ExistingInactiveSupplierRelationship_MayRemain()
    {
        var supplier = Supplier.Create("SUP-000001", "Historic Provider", "Hosting");
        var contract = Contract.Create(
            "CON-000001",
            supplier.Id,
            "Old Server",
            "Hosting",
            null,
            ContractStatus.Active,
            new DateOnly(2025, 1, 1),
            null,
            null,
            null,
            false,
            null,
            50m,
            "EUR",
            ContractPaymentFrequency.Monthly,
            new DateOnly(2025, 1, 1),
            null);
        supplier.Deactivate();
        var contracts = new FakeContractRepository(contract);
        var service = CreateService(contracts, new FakeSupplierRepository(supplier));

        var result = await service.UpdateAsync(new UpdateContractRequest(
            contract.Id,
            supplier.Id,
            "Old Server – updated",
            "Hosting",
            null,
            ContractStatus.NoticeGiven,
            new DateOnly(2025, 1, 1),
            new DateOnly(2026, 12, 31),
            new DateOnly(2026, 11, 30),
            30,
            false,
            null,
            50m,
            "EUR",
            ContractPaymentFrequency.Monthly,
            new DateOnly(2025, 1, 1),
            "Historischer Vertrag"));

        Assert.Equal("Old Server – updated", result.Title);
        Assert.Equal(ContractStatus.NoticeGiven, result.Status);
    }

    [Fact]
    public async Task ProjectExpectedPaymentsAsync_ReturnsCalculatedProjection()
    {
        var supplier = Supplier.Create("SUP-000001", "Provider", "Software");
        var contract = Contract.Create(
            "CON-000001",
            supplier.Id,
            "License",
            "Software",
            null,
            ContractStatus.Active,
            new DateOnly(2026, 1, 1),
            null,
            null,
            null,
            false,
            null,
            120m,
            "EUR",
            ContractPaymentFrequency.Quarterly,
            new DateOnly(2026, 1, 15),
            null);
        var service = CreateService(
            new FakeContractRepository(contract),
            new FakeSupplierRepository(supplier));

        var result = await service.ProjectExpectedPaymentsAsync(
            contract.Id,
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 8, 31));

        Assert.Equal(3, result.Count);
        Assert.Equal(new DateOnly(2026, 7, 15), result[^1].DueDate);
    }

    private static CreateContractRequest CreateRequest(Guid supplierId)
        => new(
            supplierId,
            "Managed Server",
            "Hosting",
            "EXT-4711",
            ContractStatus.Active,
            new DateOnly(2026, 8, 1),
            null,
            new DateOnly(2027, 6, 30),
            30,
            true,
            12,
            49.90m,
            "EUR",
            ContractPaymentFrequency.Monthly,
            new DateOnly(2026, 8, 15),
            "Test");

    private static ContractService CreateService(
        FakeContractRepository contracts,
        FakeSupplierRepository suppliers)
        => new(
            contracts,
            suppliers,
            new FakeDocumentRepository(),
            new FakeClock(Now));

    private sealed class FakeContractRepository : IContractRepository
    {
        private readonly List<Contract> _items = [];

        public FakeContractRepository(params Contract[] contracts)
            => _items.AddRange(contracts);

        public Contract? Saved { get; private set; }

        public Task<string> ReserveNextContractNumberAsync(CancellationToken cancellationToken = default)
            => Task.FromResult("CON-000001");

        public Task AddAsync(Contract contract, CancellationToken cancellationToken = default)
        {
            Saved = contract;
            _items.Add(contract);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Contract contract, CancellationToken cancellationToken = default)
        {
            Saved = contract;
            return Task.CompletedTask;
        }

        public Task<Contract?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(item => item.Id == id) ?? (Saved?.Id == id ? Saved : null));

        public Task<IReadOnlyList<Contract>> SearchAsync(
            ContractSearchCriteria criteria,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Contract>>(_items.ToArray());
    }

    private sealed class FakeSupplierRepository : ISupplierRepository
    {
        private readonly Supplier _supplier;
        public FakeSupplierRepository(Supplier supplier) => _supplier = supplier;
        public Task<string> ReserveNextSupplierNumberAsync(CancellationToken cancellationToken = default)
            => Task.FromResult("SUP-999999");
        public Task AddAsync(Supplier supplier, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(Supplier supplier, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Supplier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_supplier.Id == id ? _supplier : null);
        public Task<IReadOnlyList<Supplier>> SearchAsync(string? searchText, bool includeInactive, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Supplier>>([_supplier]);
    }

    private sealed class FakeDocumentRepository : IDocumentRepository
    {
        public Task AddAsync(ArchivedDocument document, IReadOnlyCollection<DocumentLink> initialLinks, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
        public Task UpdateMetadataAsync(ArchivedDocument document, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
        public Task<ArchivedDocument?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult<ArchivedDocument?>(null);
        public Task<ArchivedDocument?> GetBySha256Async(string sha256Hash, CancellationToken cancellationToken = default)
            => Task.FromResult<ArchivedDocument?>(null);
        public Task<IReadOnlyList<ArchivedDocument>> SearchAsync(DocumentSearchCriteria criteria, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ArchivedDocument>>([]);
        public Task<bool> AddLinkIfMissingAsync(DocumentLink link, CancellationToken cancellationToken = default)
            => Task.FromResult(true);
        public Task<IReadOnlyList<DocumentLink>> GetLinksAsync(Guid documentId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<DocumentLink>>([]);
        public Task<IReadOnlyList<DocumentLink>> GetLinksByTargetAsync(DocumentLinkTargetType targetType, Guid targetId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<DocumentLink>>([]);
    }

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow) => UtcNow = utcNow;
        public DateTimeOffset UtcNow { get; }
    }
}
