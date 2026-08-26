using Sasd.FinanceControl.Application.Categories;
using Sasd.FinanceControl.Application.Payments;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Application.Tests;

public sealed class PaymentAssignmentServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 26, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task SaveAsync_NewResolvedAssignment_PersistsSupplierAndCategory()
    {
        var supplier = Supplier.Create("SUP-000001", "Example GmbH", "Hosting");
        var category = Category.Create("Hosting");
        var repository = new FakePaymentAssignmentRepository(CreateDetails(11));
        var service = new PaymentAssignmentService(
            repository,
            new FakeSupplierRepository(supplier),
            new FakeCategoryRepository(category),
            new FakeClock(Now));

        var result = await service.SaveAsync(new SavePaymentAssignmentRequest(
            11,
            supplier.Id,
            category.Id,
            PaymentResolutionStatus.Resolved,
            "Beleg geprüft"));

        Assert.NotNull(repository.Saved);
        Assert.Equal(supplier.Id, repository.Saved!.SupplierId);
        Assert.Equal(category.Id, repository.Saved.CategoryId);
        Assert.Equal(PaymentResolutionStatus.Resolved, repository.Saved.ResolutionStatus);
        Assert.Equal(Now, repository.Saved.CreatedAtUtc);
        Assert.Equal(PaymentResolutionStatus.Resolved, result.ResolutionStatus);
    }

    [Fact]
    public async Task SaveAsync_InactiveSupplierCannotBeNewlyAssigned()
    {
        var supplier = Supplier.Create("SUP-000001", "Old Supplier", "Other");
        supplier.Deactivate();
        var repository = new FakePaymentAssignmentRepository(CreateDetails(12));
        var service = new PaymentAssignmentService(
            repository,
            new FakeSupplierRepository(supplier),
            new FakeCategoryRepository(),
            new FakeClock(Now));

        var action = () => service.SaveAsync(new SavePaymentAssignmentRequest(
            12,
            supplier.Id,
            null,
            PaymentResolutionStatus.Resolved,
            null));

        await Assert.ThrowsAsync<InvalidOperationException>(action);
        Assert.Null(repository.Saved);
    }

    [Fact]
    public async Task SaveAsync_ExistingInactiveSupplierMayRemainForHistoricalEdit()
    {
        var supplier = Supplier.Create("SUP-000001", "Historic Supplier", "Other");
        supplier.Deactivate();
        var existing = PaymentAssignment.Create(
            13,
            supplier.Id,
            null,
            PaymentResolutionStatus.Resolved,
            "alte Zuordnung",
            Now.AddDays(-1));
        var repository = new FakePaymentAssignmentRepository(
            CreateDetails(13) with
            {
                SupplierId = supplier.Id,
                SupplierNumber = supplier.SupplierNumber,
                SupplierName = supplier.SupplierName,
                ResolutionStatus = PaymentResolutionStatus.Resolved,
                AssignmentCreatedAtUtc = existing.CreatedAtUtc,
                AssignmentUpdatedAtUtc = existing.UpdatedAtUtc,
            },
            existing);
        var service = new PaymentAssignmentService(
            repository,
            new FakeSupplierRepository(supplier),
            new FakeCategoryRepository(),
            new FakeClock(Now));

        await service.SaveAsync(new SavePaymentAssignmentRequest(
            13,
            supplier.Id,
            null,
            PaymentResolutionStatus.Resolved,
            "Notiz ergänzt"));

        Assert.NotNull(repository.Saved);
        Assert.Equal(supplier.Id, repository.Saved!.SupplierId);
        Assert.Equal(existing.CreatedAtUtc, repository.Saved.CreatedAtUtc);
        Assert.Equal(Now, repository.Saved.UpdatedAtUtc);
    }

    private static PaymentAssignmentDetails CreateDetails(int transactionId)
        => new(
            transactionId,
            Guid.NewGuid(),
            "Geschäftskonto",
            new DateOnly(2026, 8, 26),
            new DateOnly(2026, 8, 26),
            -25m,
            "EUR",
            "debit",
            "Example payment",
            "Example GmbH",
            null,
            null,
            null,
            null,
            false,
            null,
            null,
            null,
            null,
            null,
            PaymentResolutionStatus.Unresolved,
            null,
            null,
            null);

    private sealed class FakePaymentAssignmentRepository : IPaymentAssignmentRepository
    {
        private PaymentAssignmentDetails _details;
        private readonly PaymentAssignment? _existing;

        public FakePaymentAssignmentRepository(
            PaymentAssignmentDetails details,
            PaymentAssignment? existing = null)
        {
            _details = details;
            _existing = existing;
        }

        public PaymentAssignment? Saved { get; private set; }

        public Task<PaymentAssignment?> GetByTransactionIdAsync(
            int bankTransactionId,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Saved ?? _existing);

        public Task UpsertAsync(
            PaymentAssignment assignment,
            CancellationToken cancellationToken = default)
        {
            Saved = assignment;
            _details = _details with
            {
                SupplierId = assignment.SupplierId,
                CategoryId = assignment.CategoryId,
                ResolutionStatus = assignment.ResolutionStatus,
                Note = assignment.Note,
                AssignmentCreatedAtUtc = assignment.CreatedAtUtc,
                AssignmentUpdatedAtUtc = assignment.UpdatedAtUtc,
            };
            return Task.CompletedTask;
        }

        public Task<PaymentAssignmentDetails?> GetDetailsAsync(
            int bankTransactionId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<PaymentAssignmentDetails?>(
                bankTransactionId == _details.BankTransactionId ? _details : null);

        public Task<IReadOnlyList<PaymentAssignmentListItem>> SearchAsync(
            PaymentAssignmentSearchCriteria criteria,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<PaymentAssignmentListItem>>([]);
    }

    private sealed class FakeSupplierRepository : ISupplierRepository
    {
        private readonly Supplier? _supplier;
        public FakeSupplierRepository(Supplier? supplier = null) => _supplier = supplier;
        public Task<string> ReserveNextSupplierNumberAsync(CancellationToken cancellationToken = default)
            => Task.FromResult("SUP-999999");
        public Task AddAsync(Supplier supplier, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(Supplier supplier, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Supplier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_supplier?.Id == id ? _supplier : null);
        public Task<IReadOnlyList<Supplier>> SearchAsync(string? searchText, bool includeInactive, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Supplier>>(_supplier is null ? [] : [_supplier]);
    }

    private sealed class FakeCategoryRepository : ICategoryRepository
    {
        private readonly Category? _category;
        public FakeCategoryRepository(Category? category = null) => _category = category;
        public Task AddAsync(Category category, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(Category category, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_category?.Id == id ? _category : null);
        public Task<IReadOnlyList<Category>> GetAllAsync(bool includeInactive, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Category>>(_category is null ? [] : [_category]);
    }

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow) => UtcNow = utcNow;
        public DateTimeOffset UtcNow { get; }
    }
}
