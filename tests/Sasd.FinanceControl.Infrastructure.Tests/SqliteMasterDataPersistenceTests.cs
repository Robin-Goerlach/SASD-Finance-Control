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
    public async Task SupplierRepository_AddTwoSuppliers_KeepsBothRowsIndependent()
    {
        // Regression for the Milestone-6 UI race: clicking "Neu" after editing
        // a supplier must never turn the following create operation into an
        // update of the previously selected row. Persistence is verified here
        // independently from WinForms so a future regression is easier to
        // localize.
        await CreateInitializer().InitializeAsync();
        var repository = new SqliteSupplierRepository(_connectionFactory, _clock);

        var sparkasse = Supplier.Create(
            await repository.ReserveNextSupplierNumberAsync(),
            "Sparkasse Darmstadt",
            "Bank");
        await repository.AddAsync(sparkasse);

        var telekom = Supplier.Create(
            await repository.ReserveNextSupplierNumberAsync(),
            "Telekom Deutschland GmbH",
            "Telekommunikation");
        await repository.AddAsync(telekom);

        var all = await repository.SearchAsync(null, includeInactive: false);
        var restoredSparkasse = await repository.GetByIdAsync(sparkasse.Id);

        Assert.Equal(2, all.Count);
        Assert.Contains(all, item => item.Id == sparkasse.Id && item.SupplierName == "Sparkasse Darmstadt");
        Assert.Contains(all, item => item.Id == telekom.Id && item.SupplierName == "Telekom Deutschland GmbH");
        Assert.NotNull(restoredSparkasse);
        Assert.Equal("Sparkasse Darmstadt", restoredSparkasse!.SupplierName);
    }

    [Fact]
    public async Task SupplierRepository_NonMatchingSearch_CanHidePersistedSupplierWithoutDeletingIt()
    {
        // This documents the distinction behind the Milestone-13 UI fix:
        // a successfully persisted supplier may legitimately be absent from a
        // filtered list. The UI therefore performs a read-back after saving
        // and clears a hiding filter before concluding that the row vanished.
        await CreateInitializer().InitializeAsync();
        var repository = new SqliteSupplierRepository(_connectionFactory, _clock);

        var supplier = Supplier.Create(
            await repository.ReserveNextSupplierNumberAsync(),
            "Example Security GmbH",
            "Security");
        await repository.AddAsync(supplier);

        var filtered = await repository.SearchAsync("does-not-match", includeInactive: false);
        var restored = await repository.GetByIdAsync(supplier.Id);

        Assert.Empty(filtered);
        Assert.NotNull(restored);
        Assert.Equal("Example Security GmbH", restored!.SupplierName);
    }

    [Fact]
    public async Task CategoryRepository_AddTwoCategories_KeepsBothRowsIndependent()
    {
        await CreateInitializer().InitializeAsync();
        var repository = new SqliteCategoryRepository(_connectionFactory, _clock);
        var banking = Category.Create("Bankgebühren");
        var telecom = Category.Create("Telekommunikation");

        await repository.AddAsync(banking);
        await repository.AddAsync(telecom);

        var all = await repository.GetAllAsync(includeInactive: false);

        Assert.Equal(2, all.Count);
        Assert.Contains(all, item => item.Id == banking.Id && item.Name == "Bankgebühren");
        Assert.Contains(all, item => item.Id == telecom.Id && item.Name == "Telekommunikation");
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
    public async Task BankAccountRepository_AddTwoAccounts_KeepsBothRowsIndependent()
    {
        await CreateInitializer().InitializeAsync();
        var repository = new SqliteBankAccountRepository(_connectionFactory, _clock);
        var first = BankAccount.Create(
            "Geschäftskonto",
            "Example Bank",
            "SASD GmbH",
            "DE89370400440532013000",
            null,
            "EUR");
        var second = BankAccount.Create(
            "Rücklagenkonto",
            "Example Bank",
            "SASD GmbH",
            "DE12500105170648489890",
            null,
            "EUR");

        await repository.AddAsync(first);
        await repository.AddAsync(second);

        var all = await repository.SearchAsync(null, includeInactive: false);

        Assert.Equal(2, all.Count);
        Assert.Contains(all, item => item.Id == first.Id);
        Assert.Contains(all, item => item.Id == second.Id);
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
