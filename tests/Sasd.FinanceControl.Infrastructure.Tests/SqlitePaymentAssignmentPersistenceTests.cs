using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Sasd.FinanceControl.Application.Payments;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Sasd.FinanceControl.Infrastructure.Persistence;
using Sasd.FinanceControl.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Sasd.FinanceControl.Infrastructure.Tests;

public sealed class SqlitePaymentAssignmentPersistenceTests : IDisposable
{
    private readonly string _directory;
    private readonly string _databasePath;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 8, 26, 13, 0, 0, TimeSpan.Zero));

    public SqlitePaymentAssignmentPersistenceTests()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "SasdFinancePaymentAssignmentTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _databasePath = Path.Combine(_directory, "finance-control-test.db");
        _connectionFactory = new SqliteConnectionFactory(_databasePath);
    }

    [Fact]
    public async Task SearchAsync_UnassignedImportedTransaction_IsAutomaticallyUnresolved()
    {
        await CreateInitializer().InitializeAsync();
        var account = await CreateAccountAsync();
        var transactionId = await InsertTransactionAsync(account.Id, -19.95m, "Unassigned hosting payment");
        var repository = new SqlitePaymentAssignmentRepository(_connectionFactory);

        var items = await repository.SearchAsync(new PaymentAssignmentSearchCriteria(
            account.Id,
            null,
            null,
            null,
            null,
            PaymentResolutionStatus.Unresolved));

        var item = Assert.Single(items);
        Assert.Equal(transactionId, item.BankTransactionId);
        Assert.Equal(PaymentResolutionStatus.Unresolved, item.ResolutionStatus);
        Assert.Null(item.SupplierId);
        Assert.Null(item.CategoryId);
        Assert.Null(await repository.GetByTransactionIdAsync(transactionId));
    }

    [Fact]
    public async Task UpsertAsync_AssignmentJoinsMasterData_WithoutChangingBankSource()
    {
        await CreateInitializer().InitializeAsync();
        var account = await CreateAccountAsync();
        var transactionId = await InsertTransactionAsync(account.Id, -49.90m, "Managed server");

        var supplierRepository = new SqliteSupplierRepository(_connectionFactory, _clock);
        var supplierNumber = await supplierRepository.ReserveNextSupplierNumberAsync();
        var supplier = Supplier.Create(supplierNumber, "Example Hosting GmbH", "Hosting");
        await supplierRepository.AddAsync(supplier);

        var categoryRepository = new SqliteCategoryRepository(_connectionFactory, _clock);
        var category = Category.Create("Hosting");
        await categoryRepository.AddAsync(category);

        var repository = new SqlitePaymentAssignmentRepository(_connectionFactory);
        var assignment = PaymentAssignment.Create(
            transactionId,
            supplier.Id,
            category.Id,
            PaymentResolutionStatus.Resolved,
            "Monatlicher Server",
            _clock.UtcNow);

        await repository.UpsertAsync(assignment);
        var details = await repository.GetDetailsAsync(transactionId);

        Assert.NotNull(details);
        Assert.Equal("Example Hosting GmbH", details!.SupplierName);
        Assert.Equal("Hosting", details.CategoryName);
        Assert.Equal(PaymentResolutionStatus.Resolved, details.ResolutionStatus);
        Assert.Equal("Monatlicher Server", details.Note);

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        await using var amountCommand = connection.CreateCommand();
        amountCommand.CommandText = "SELECT amount_decimal FROM bank_transactions WHERE id = $id;";
        amountCommand.Parameters.AddWithValue("$id", transactionId);
        var storedAmount = Convert.ToString(
            await amountCommand.ExecuteScalarAsync(),
            CultureInfo.InvariantCulture);

        Assert.Equal("-49.9", storedAmount);
    }

    [Fact]
    public async Task Migration4_AssignmentCanBeUpdatedButCannotBeDeleted()
    {
        await CreateInitializer().InitializeAsync();
        var account = await CreateAccountAsync();
        var transactionId = await InsertTransactionAsync(account.Id, 100m, "Incoming payment");
        var categoryRepository = new SqliteCategoryRepository(_connectionFactory, _clock);
        var category = Category.Create("Sonstige Einnahmen");
        await categoryRepository.AddAsync(category);

        var repository = new SqlitePaymentAssignmentRepository(_connectionFactory);
        var assignment = PaymentAssignment.Create(
            transactionId,
            null,
            category.Id,
            PaymentResolutionStatus.Resolved,
            "Initial",
            _clock.UtcNow);
        await repository.UpsertAsync(assignment);

        assignment.Update(
            null,
            category.Id,
            PaymentResolutionStatus.Resolved,
            "Korrigierte Notiz",
            _clock.UtcNow.AddMinutes(1));
        await repository.UpsertAsync(assignment);

        var restored = await repository.GetByTransactionIdAsync(transactionId);
        Assert.NotNull(restored);
        Assert.Equal("Korrigierte Notiz", restored!.Note);
        Assert.Equal(_clock.UtcNow, restored.CreatedAtUtc);

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        var deleteException = await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText =
                "DELETE FROM bank_transaction_assignments WHERE bank_transaction_id = $id;";
            command.Parameters.AddWithValue("$id", transactionId);
            await command.ExecuteNonQueryAsync();
        });

        Assert.Contains("cannot be deleted", deleteException.Message, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private SqliteDatabaseInitializer CreateInitializer()
        => new(_connectionFactory, _clock, NullLogger<SqliteDatabaseInitializer>.Instance);

    private async Task<BankAccount> CreateAccountAsync()
    {
        var repository = new SqliteBankAccountRepository(_connectionFactory, _clock);
        var account = BankAccount.Create(
            "Geschäftskonto",
            "Example Bank",
            "SASD GmbH",
            "DE89370400440532013000",
            null,
            "EUR");
        await repository.AddAsync(account);
        return account;
    }

    private async Task<int> InsertTransactionAsync(Guid accountId, decimal amount, string description)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO bank_transactions (
                bank_account_id, booking_date, value_date, amount_decimal,
                currency_code, direction, raw_description, counterparty_name,
                counterparty_iban, mandate_reference, end_to_end_id, bank_reference,
                transaction_hash, is_reversal, imported_at_utc)
            VALUES (
                $accountId, '2026-08-26', '2026-08-26', $amount,
                'EUR', $direction, $description, 'Example Counterparty',
                NULL, NULL, NULL, NULL,
                $hash, 0, $importedAtUtc);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$accountId", accountId.ToString("D"));
        command.Parameters.AddWithValue("$amount", amount.ToString("G29", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$direction", amount < 0 ? "debit" : "credit");
        command.Parameters.AddWithValue("$description", description);
        command.Parameters.AddWithValue("$hash", Guid.NewGuid().ToString("N").PadRight(64, 'A'));
        command.Parameters.AddWithValue("$importedAtUtc", _clock.UtcNow.ToString("O"));

        return Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow) => UtcNow = utcNow;
        public DateTimeOffset UtcNow { get; }
    }
}
