using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Sasd.FinanceControl.Infrastructure.Persistence;
using Sasd.FinanceControl.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Sasd.FinanceControl.Infrastructure.Tests;

public sealed class SqliteMasterDataPersistenceTests : IDisposable
{
    private readonly string _directory;
    private readonly string _databasePath;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 8, 25, 18, 0, 0, TimeSpan.Zero));

    public SqliteMasterDataPersistenceTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "SasdFinanceControlTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _databasePath = Path.Combine(_directory, "finance-control-test.db");
        _connectionFactory = new SqliteConnectionFactory(_databasePath);
    }

    [Fact]
    public async Task InitializeAsync_NewDatabase_AppliesMasterDataMigrationOnce()
    {
        var initializer = CreateInitializer();

        await initializer.InitializeAsync();
        await initializer.InitializeAsync();

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM schema_migrations WHERE version = 1;";
        var count = Convert.ToInt64(await command.ExecuteScalarAsync());

        Assert.Equal(1L, count);
        Assert.True(File.Exists(_databasePath));
    }

    [Fact]
    public async Task SupplierRepository_RoundTrip_PreservesMasterDataAndSequence()
    {
        await CreateInitializer().InitializeAsync();
        var repository = new SqliteSupplierRepository(_connectionFactory, _clock);

        var firstNumber = await repository.ReserveNextSupplierNumberAsync();
        var secondNumber = await repository.ReserveNextSupplierNumberAsync();
        var supplier = Supplier.Create(
            firstNumber,
            "Example Hosting GmbH",
            "Hosting",
            email: "finance@example.test",
            city: "Darmstadt",
            countryCode: "DE",
            paymentTermsDays: 14);

        await repository.AddAsync(supplier);
        var restored = await repository.GetByIdAsync(supplier.Id);

        Assert.Equal("SUP-000001", firstNumber);
        Assert.Equal("SUP-000002", secondNumber);
        Assert.NotNull(restored);
        Assert.Equal(supplier.SupplierName, restored!.SupplierName);
        Assert.Equal("finance@example.test", restored.Email);
        Assert.Equal("Darmstadt", restored.City);
        Assert.True(restored.IsActive);
    }

    [Fact]
    public async Task CategoryRepository_DuplicateSiblingName_ThrowsFriendlyException()
    {
        await CreateInitializer().InitializeAsync();
        var repository = new SqliteCategoryRepository(_connectionFactory, _clock);
        var parent = Category.Create("IT");
        await repository.AddAsync(parent);
        await repository.AddAsync(Category.Create("Hosting", parentId: parent.Id));

        var action = () => repository.AddAsync(Category.Create(" hosting ", parentId: parent.Id));

        await Assert.ThrowsAsync<DuplicateMasterDataException>(action);
    }

    [Fact]
    public async Task BankAccountRepository_DuplicateIban_ThrowsFriendlyException()
    {
        await CreateInitializer().InitializeAsync();
        var repository = new SqliteBankAccountRepository(_connectionFactory, _clock);
        var account1 = BankAccount.Create(
            "Geschäftskonto",
            "Example Bank",
            "SASD GmbH",
            "DE89370400440532013000",
            null,
            "EUR");
        var account2 = BankAccount.Create(
            "Zweites Label",
            "Example Bank",
            "SASD GmbH",
            "DE89 3704 0044 0532 0130 00",
            null,
            "EUR");

        await repository.AddAsync(account1);
        var action = () => repository.AddAsync(account2);

        await Assert.ThrowsAsync<DuplicateMasterDataException>(action);
    }

    public void Dispose()
    {
        // Pooled SQLite handles can keep files open briefly on Windows. Clear
        // them explicitly so test cleanup remains deterministic.
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private SqliteDatabaseInitializer CreateInitializer()
        => new(_connectionFactory, _clock, NullLogger<SqliteDatabaseInitializer>.Instance);

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; }
    }
}
