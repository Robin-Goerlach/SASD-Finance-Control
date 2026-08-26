using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Application.Tests;

public sealed class SupplierServiceTests
{
    [Fact]
    public async Task CreateAsync_UsesReservedNumberAndPersistsSupplier()
    {
        var repository = new InMemorySupplierRepository();
        var service = new SupplierService(repository);

        var created = await service.CreateAsync(new CreateSupplierRequest(
            "Example Hosting GmbH",
            "Hosting",
            null, null, null, null, null, null, null, "DE", null, null, 14, null));

        Assert.Equal("SUP-000001", created.SupplierNumber);
        Assert.Single(repository.Items);
        Assert.Equal(created.Id, repository.Items[0].Id);
    }

    private sealed class InMemorySupplierRepository : ISupplierRepository
    {
        private long _sequence;
        public List<Supplier> Items { get; } = [];

        public Task<string> ReserveNextSupplierNumberAsync(CancellationToken cancellationToken = default)
        {
            _sequence++;
            return Task.FromResult($"SUP-{_sequence:000000}");
        }

        public Task AddAsync(Supplier supplier, CancellationToken cancellationToken = default)
        {
            Items.Add(supplier);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Supplier supplier, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<Supplier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(Items.FirstOrDefault(item => item.Id == id));

        public Task<IReadOnlyList<Supplier>> SearchAsync(
            string? searchText,
            bool includeInactive,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Supplier>>(Items.ToArray());
    }
}
