using Sasd.FinanceControl.Application.Categories;
using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Application.Tests;

public sealed class CategoryServiceTests
{
    [Fact]
    public async Task UpdateAsync_WhenParentIsDescendant_RejectsCycle()
    {
        var repository = new InMemoryCategoryRepository();
        var service = new CategoryService(repository);

        var root = await service.CreateAsync(new CreateCategoryRequest("IT", null, null));
        var child = await service.CreateAsync(new CreateCategoryRequest("Hosting", null, root.Id));

        var action = () => service.UpdateAsync(
            new UpdateCategoryRequest(root.Id, "IT", null, child.Id));

        var exception = await Assert.ThrowsAsync<ArgumentException>(action);
        Assert.Contains("Kreis", exception.Message);
    }

    private sealed class InMemoryCategoryRepository : ICategoryRepository
    {
        private readonly List<Category> _items = [];

        public Task AddAsync(Category category, CancellationToken cancellationToken = default)
        {
            _items.Add(category);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Category category, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(item => item.Id == id));

        public Task<IReadOnlyList<Category>> GetAllAsync(
            bool includeInactive,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Category>>(
                _items.Where(item => includeInactive || item.IsActive).ToArray());
    }
}
