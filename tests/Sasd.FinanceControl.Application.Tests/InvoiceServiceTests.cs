using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Invoices;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Application.Tests;

public sealed class InvoiceServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 26, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateAsync_ActiveSupplier_ReservesNumberAndPersistsLines()
    {
        var supplier = Supplier.Create("SUP-000001", "Telekom Deutschland GmbH", "Telekommunikation");
        var repository = new FakeInvoiceRepository();
        var service = CreateService(repository, supplier);

        var result = await service.CreateAsync(CreateRequest(supplier.Id));

        Assert.NotNull(repository.Saved);
        Assert.Equal("INV-000001", result.InvoiceNumber);
        Assert.Equal("Telekom Deutschland GmbH", result.SupplierName);
        Assert.Equal(2, result.Lines.Count);
        Assert.Equal(35.70m, result.GrossAmount);
    }

    [Fact]
    public async Task CreateAsync_InactiveSupplier_IsRejected()
    {
        var supplier = Supplier.Create("SUP-000001", "Old Vendor", "Other");
        supplier.Deactivate();
        var repository = new FakeInvoiceRepository();
        var service = CreateService(repository, supplier);

        var action = () => service.CreateAsync(CreateRequest(supplier.Id));

        await Assert.ThrowsAsync<InvalidOperationException>(action);
        Assert.Null(repository.Saved);
    }

    [Fact]
    public async Task CreateAsync_DuplicateExternalNumberForSameSupplier_IsRejected()
    {
        var supplier = Supplier.Create("SUP-000001", "Vendor", "Other");
        var repository = new FakeInvoiceRepository { ExternalNumberExists = true };
        var service = CreateService(repository, supplier);

        var action = () => service.CreateAsync(CreateRequest(supplier.Id));

        await Assert.ThrowsAsync<DuplicateMasterDataException>(action);
    }

    [Fact]
    public async Task UpdateAsync_ExistingLineId_IsPreserved()
    {
        var supplier = Supplier.Create("SUP-000001", "Vendor", "Other");
        var line = InvoiceLine.Create(1, "Old", 1m, "Stück", 10m, 19m);
        var invoice = Invoice.Create(
            "INV-000001",
            supplier.Id,
            "EXT-1",
            new DateOnly(2026, 8, 20),
            null,
            null,
            null,
            InvoiceStatus.Open,
            "EUR",
            null,
            [line]);
        var repository = new FakeInvoiceRepository(invoice);
        var service = CreateService(repository, supplier);

        var result = await service.UpdateAsync(new UpdateInvoiceRequest(
            invoice.Id,
            supplier.Id,
            "EXT-1",
            invoice.InvoiceDate,
            null,
            null,
            null,
            InvoiceStatus.Open,
            "EUR",
            null,
            [new InvoiceLineRequest(line.Id, "Updated", 2m, "Stück", 10m, 19m)]));

        Assert.Equal(line.Id, result.Lines[0].Id);
        Assert.Equal("Updated", result.Lines[0].Description);
    }

    private static CreateInvoiceRequest CreateRequest(Guid supplierId)
        => new(
            supplierId,
            "RE-2026-100",
            new DateOnly(2026, 8, 26),
            new DateOnly(2026, 9, 9),
            null,
            null,
            InvoiceStatus.Open,
            "EUR",
            "Test invoice",
            [
                new InvoiceLineRequest(null, "Grundgebühr", 1m, "Monat", 20m, 19m),
                new InvoiceLineRequest(null, "Option", 1m, "Monat", 10m, 19m),
            ]);

    private static InvoiceService CreateService(FakeInvoiceRepository invoices, Supplier supplier)
        => new(
            invoices,
            new FakeSupplierRepository(supplier),
            new FakeDocumentRepository(),
            new FakeClock(Now));

    private sealed class FakeInvoiceRepository : IInvoiceRepository
    {
        private readonly Dictionary<Guid, Invoice> _items = [];

        public FakeInvoiceRepository(params Invoice[] invoices)
        {
            foreach (var invoice in invoices)
            {
                _items[invoice.Id] = invoice;
            }
        }

        public Invoice? Saved { get; private set; }
        public bool ExternalNumberExists { get; set; }

        public Task<string> ReserveNextInvoiceNumberAsync(CancellationToken cancellationToken = default)
            => Task.FromResult("INV-000001");

        public Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default)
        {
            Saved = invoice;
            _items[invoice.Id] = invoice;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Invoice invoice, CancellationToken cancellationToken = default)
        {
            Saved = invoice;
            _items[invoice.Id] = invoice;
            return Task.CompletedTask;
        }

        public Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.GetValueOrDefault(id));

        public Task<IReadOnlyList<Invoice>> SearchAsync(InvoiceSearchCriteria criteria, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Invoice>>(_items.Values.ToArray());

        public Task<bool> ExternalInvoiceNumberExistsAsync(Guid supplierId, string externalInvoiceNumber, Guid? excludingInvoiceId, CancellationToken cancellationToken = default)
            => Task.FromResult(ExternalNumberExists);
    }

    private sealed class FakeSupplierRepository : ISupplierRepository
    {
        private readonly Supplier _supplier;
        public FakeSupplierRepository(Supplier supplier) => _supplier = supplier;
        public Task<string> ReserveNextSupplierNumberAsync(CancellationToken cancellationToken = default) => Task.FromResult("SUP-000002");
        public Task AddAsync(Supplier supplier, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(Supplier supplier, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Supplier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_supplier.Id == id ? _supplier : null);
        public Task<IReadOnlyList<Supplier>> SearchAsync(string? searchText, bool includeInactive, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Supplier>>([_supplier]);
    }

    private sealed class FakeDocumentRepository : IDocumentRepository
    {
        public Task AddAsync(ArchivedDocument document, IReadOnlyCollection<DocumentLink> initialLinks, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateMetadataAsync(ArchivedDocument document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<ArchivedDocument?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<ArchivedDocument?>(null);
        public Task<ArchivedDocument?> GetBySha256Async(string sha256Hash, CancellationToken cancellationToken = default) => Task.FromResult<ArchivedDocument?>(null);
        public Task<IReadOnlyList<ArchivedDocument>> SearchAsync(DocumentSearchCriteria criteria, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ArchivedDocument>>([]);
        public Task<bool> AddLinkIfMissingAsync(DocumentLink link, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<IReadOnlyList<DocumentLink>> GetLinksAsync(Guid documentId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DocumentLink>>([]);
        public Task<IReadOnlyList<DocumentLink>> GetLinksByTargetAsync(DocumentLinkTargetType targetType, Guid targetId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DocumentLink>>([]);
    }

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow) => UtcNow = utcNow;
        public DateTimeOffset UtcNow { get; }
    }
}
