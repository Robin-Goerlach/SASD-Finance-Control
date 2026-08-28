using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Sasd.FinanceControl.Application.Banking;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Sasd.FinanceControl.Infrastructure.Documents;
using Sasd.FinanceControl.Infrastructure.Persistence;
using Sasd.FinanceControl.Infrastructure.Persistence.Repositories;
using Sasd.FinanceControl.Import.Banking;
using Xunit;

namespace Sasd.FinanceControl.Infrastructure.Tests;

public sealed class SqliteBankingPersistenceTests : IDisposable
{
    private readonly string _directory;
    private readonly string _databasePath;
    private readonly string _archiveDirectory;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 8, 26, 6, 0, 0, TimeSpan.Zero));

    public SqliteBankingPersistenceTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "SasdFinanceBankingTests", Guid.NewGuid().ToString("N"));
        _archiveDirectory = Path.Combine(_directory, "documents");
        Directory.CreateDirectory(_directory);
        _databasePath = Path.Combine(_directory, "finance-control-test.db");
        _connectionFactory = new SqliteConnectionFactory(_databasePath);
    }

    [Fact]
    public async Task ImportAsync_OverlappingStatements_ReusesExistingTransaction()
    {
        await CreateInitializer().InitializeAsync();
        var accountRepository = new SqliteBankAccountRepository(_connectionFactory, _clock);
        var account = BankAccount.Create(
            "Geschäftskonto", "Example Bank", "SASD GmbH", "DE89370400440532013000", null, "EUR");
        await accountRepository.AddAsync(account);

        var firstDocument = await ArchiveSourceAsync("statement-a.csv", "first statement");
        var secondDocument = await ArchiveSourceAsync("statement-b.csv", "second statement");
        var repository = new SqliteBankingRepository(_connectionFactory);

        var firstStatement = BankStatement.Create(
            account.Id, "statement-a.csv", new string('A', 64), "CSV", firstDocument,
            new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 2), null, null, null, "EUR", _clock.UtcNow);
        var shared = CreateTransaction(account.Id, new DateOnly(2026, 8, 1), -10m, new string('1', 64), "Shared");
        var firstOnly = CreateTransaction(account.Id, new DateOnly(2026, 8, 2), -20m, new string('2', 64), "First only");

        var firstResult = await repository.ImportAsync(firstStatement,
        [
            new BankStatementTransactionImport(shared, 2),
            new BankStatementTransactionImport(firstOnly, 3),
        ]);

        var secondStatement = BankStatement.Create(
            account.Id, "statement-b.csv", new string('B', 64), "CSV", secondDocument,
            new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 3), null, null, null, "EUR", _clock.UtcNow.AddMinutes(1));
        var secondOnly = CreateTransaction(account.Id, new DateOnly(2026, 8, 3), 30m, new string('3', 64), "Second only");
        var secondResult = await repository.ImportAsync(secondStatement,
        [
            new BankStatementTransactionImport(shared, 2),
            new BankStatementTransactionImport(secondOnly, 3),
        ]);

        Assert.Equal(2, firstResult.NewTransactionCount);
        Assert.Equal(1, secondResult.NewTransactionCount);
        Assert.Equal(1, secondResult.ReusedTransactionCount);

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        Assert.Equal(3L, await ScalarAsync(connection, "SELECT COUNT(*) FROM bank_transactions;"));
        Assert.Equal(4L, await ScalarAsync(connection, "SELECT COUNT(*) FROM bank_statement_transactions;"));
        Assert.Equal(2L, await ScalarAsync(connection, "SELECT COUNT(*) FROM document_links WHERE linked_entity_type = 'BankStatement';"));
    }

    [Fact]
    public async Task ImportAsync_SameStatementFileTwice_ReturnsExistingStatementWithoutDuplicates()
    {
        await CreateInitializer().InitializeAsync();
        var accountRepository = new SqliteBankAccountRepository(_connectionFactory, _clock);
        var account = BankAccount.Create(
            "Geschäftskonto", "Example Bank", "SASD GmbH", "DE89370400440532013000", null, "EUR");
        await accountRepository.AddAsync(account);
        var documentId = await ArchiveSourceAsync("statement.csv", "statement");
        var repository = new SqliteBankingRepository(_connectionFactory);
        var statement = BankStatement.Create(
            account.Id, "statement.csv", new string('C', 64), "CSV", documentId,
            new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 1), null, null, null, "EUR", _clock.UtcNow);
        var bankingTransaction = CreateTransaction(account.Id, new DateOnly(2026, 8, 1), 5m, new string('4', 64), "Credit");
        var rows = new[] { new BankStatementTransactionImport(bankingTransaction, 2) };

        await repository.ImportAsync(statement, rows);
        var duplicate = await repository.ImportAsync(statement, rows);

        Assert.True(duplicate.WasAlreadyImported);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        Assert.Equal(1L, await ScalarAsync(connection, "SELECT COUNT(*) FROM bank_statements;"));
        Assert.Equal(1L, await ScalarAsync(connection, "SELECT COUNT(*) FROM bank_transactions;"));
    }

    [Fact]
    public async Task Migration3_PersistedBankingSourceData_CannotBeUpdatedOrDeleted()
    {
        await CreateInitializer().InitializeAsync();
        var accountRepository = new SqliteBankAccountRepository(_connectionFactory, _clock);
        var account = BankAccount.Create(
            "Geschäftskonto", "Example Bank", "SASD GmbH", "DE89370400440532013000", null, "EUR");
        await accountRepository.AddAsync(account);
        var documentId = await ArchiveSourceAsync("immutable.csv", "immutable statement");
        var repository = new SqliteBankingRepository(_connectionFactory);
        var statement = BankStatement.Create(
            account.Id, "immutable.csv", new string('D', 64), "CSV", documentId,
            new DateOnly(2026, 8, 26), new DateOnly(2026, 8, 26), null, null, null, "EUR", _clock.UtcNow);
        var bankingTransaction = CreateTransaction(
            account.Id, new DateOnly(2026, 8, 26), -9.99m, new string('5', 64), "Immutable");
        await repository.ImportAsync(statement, [new BankStatementTransactionImport(bankingTransaction, 2)]);

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();

        var updateException = await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE bank_transactions SET amount_decimal = '0' WHERE transaction_hash = $hash;";
            command.Parameters.AddWithValue("$hash", new string('5', 64));
            await command.ExecuteNonQueryAsync();
        });
        Assert.True(updateException.Message.Contains("immutable", StringComparison.OrdinalIgnoreCase));

        var deleteException = await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM bank_statements WHERE id = $id;";
            command.Parameters.AddWithValue("$id", statement.Id.ToString("D"));
            await command.ExecuteNonQueryAsync();
        });
        Assert.True(deleteException.Message.Contains("immutable", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CreateManualStatementAsync_UsesParserArchiveAndImmutableDuplicatePath()
    {
        await CreateInitializer().InitializeAsync();
        var accountRepository = new SqliteBankAccountRepository(_connectionFactory, _clock);
        var account = BankAccount.Create(
            "Geschäftskonto", "Example Bank", "SASD GmbH",
            "DE89370400440532013000", null, "EUR");
        await accountRepository.AddAsync(account);
        var documentRepository = new SqliteDocumentRepository(_connectionFactory, _clock);
        var archive = new DocumentArchiveService(
            documentRepository,
            new FileSystemDocumentStorage(_archiveDirectory),
            new SqliteSupplierRepository(_connectionFactory, _clock),
            _clock);
        var service = new BankingService(
            new SqliteBankingRepository(_connectionFactory),
            accountRepository,
            new CsvBankStatementFileImporter(),
            new ManualBankStatementCsvWriter(),
            archive,
            _clock);
        var request = new ManualBankStatementRequest(
            account.Id,
            "08/2026-MANUAL",
            new DateOnly(2026, 8, 1),
            new DateOnly(2026, 8, 31),
            100m,
            85m,
            [
                new ManualBankTransactionRequest(
                    new DateOnly(2026, 8, 15), null, 25m, "debit", "Synthetic debit",
                    "Example GmbH", null, null, "E2E-DEBIT", null, false),
                new ManualBankTransactionRequest(
                    new DateOnly(2026, 8, 16), null, 10m, "credit", "Synthetic credit",
                    "Example AG", null, null, "E2E-CREDIT", null, false),
            ]);

        var first = await service.CreateManualStatementAsync(request);
        var duplicate = await service.CreateManualStatementAsync(request);

        Assert.False(first.WasAlreadyImported);
        Assert.Equal(2, first.NewTransactionCount);
        Assert.True(duplicate.WasAlreadyImported);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync();
        Assert.Equal(1L, await ScalarAsync(connection, "SELECT COUNT(*) FROM bank_statements WHERE import_source = 'Manual';"));
        Assert.Equal(2L, await ScalarAsync(connection, "SELECT COUNT(*) FROM bank_transactions;"));
        Assert.Equal(-15m, await DecimalScalarAsync(connection, "SELECT SUM(CAST(amount_decimal AS REAL)) FROM bank_transactions;"));

        await using var provenanceCommand = connection.CreateCommand();
        provenanceCommand.CommandText = "SELECT source, notes FROM documents LIMIT 1;";
        await using var reader = await provenanceCommand.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal("Banking Manual", reader.GetString(0));
        Assert.Contains("erzeugter Nachweis", reader.GetString(1), StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();

        if (!Directory.Exists(_directory))
        {
            return;
        }

        // The document archive intentionally marks imported source files as read-only.
        // Windows refuses to recursively delete a directory that still contains such
        // files. The test owns this complete temporary tree, therefore clearing only
        // the ReadOnly bit during teardown is safe and keeps production immutability
        // behavior intact.
        foreach (var filePath in Directory.EnumerateFiles(_directory, "*", SearchOption.AllDirectories))
        {
            var attributes = File.GetAttributes(filePath);
            if ((attributes & FileAttributes.ReadOnly) != 0)
            {
                File.SetAttributes(filePath, attributes & ~FileAttributes.ReadOnly);
            }
        }

        Directory.Delete(_directory, recursive: true);
    }

    private async Task<Guid> ArchiveSourceAsync(string fileName, string content)
    {
        var path = Path.Combine(_directory, fileName);
        await File.WriteAllTextAsync(path, content);
        var documentRepository = new SqliteDocumentRepository(_connectionFactory, _clock);
        var supplierRepository = new SqliteSupplierRepository(_connectionFactory, _clock);
        var service = new DocumentArchiveService(
            documentRepository,
            new FileSystemDocumentStorage(_archiveDirectory),
            supplierRepository,
            _clock);
        var result = await service.ImportAsync(new ImportDocumentRequest(
            path, DocumentType.BankStatement, null, "Test", null, null));
        return result.Document.Id;
    }

    private static BankTransaction CreateTransaction(Guid accountId, DateOnly date, decimal amount, string hash, string description)
        => BankTransaction.Create(
            accountId, date, date, amount, "EUR", amount < 0 ? "debit" : "credit", description,
            "Example", null, null, null, null, hash, false, DateTimeOffset.UtcNow);

    private SqliteDatabaseInitializer CreateInitializer()
        => new(_connectionFactory, _clock, NullLogger<SqliteDatabaseInitializer>.Instance);

    private static async Task<long> ScalarAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    private static async Task<decimal> DecimalScalarAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToDecimal(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow) => UtcNow = utcNow;
        public DateTimeOffset UtcNow { get; }
    }
}
