using Sasd.FinanceControl.Application.BankAccounts;
using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Application.Tests;

public sealed class BankAccountServiceTests
{
    [Fact]
    public async Task SetActiveAsync_DeactivatesWithoutDeletingAccount()
    {
        var repository = new InMemoryBankAccountRepository();
        var account = BankAccount.Create(
            "Geschäftskonto",
            "Example Bank",
            "SASD GmbH",
            "DE89370400440532013000",
            null,
            "EUR");
        repository.Items.Add(account);
        var service = new BankAccountService(repository);

        await service.SetActiveAsync(account.Id, false);

        Assert.False(account.IsActive);
        Assert.Single(repository.Items);
    }

    private sealed class InMemoryBankAccountRepository : IBankAccountRepository
    {
        public List<BankAccount> Items { get; } = [];

        public Task AddAsync(BankAccount account, CancellationToken cancellationToken = default)
        {
            Items.Add(account);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(BankAccount account, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<BankAccount?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(Items.FirstOrDefault(item => item.Id == id));

        public Task<IReadOnlyList<BankAccount>> SearchAsync(
            string? searchText,
            bool includeInactive,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<BankAccount>>(Items.ToArray());
    }
}
