using Sasd.FinanceControl.Application.BankAccounts;
using Sasd.FinanceControl.Application.Banking;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Application.Tests;

public sealed class BankingServiceTests
{
    [Fact]
    public async Task PreviewCsvImportAsync_IdenticalRows_GetDistinctOccurrenceFingerprints()
    {
        var account = BankAccount.Create(
            "Geschäftskonto", "Example Bank", "SASD GmbH",
            "DE89370400440532013000", null, "EUR");
        var accounts = new FakeBankAccountRepository(account);
        var banking = new CapturingBankingRepository();
        var row = new ParsedBankTransactionRow(
            2, new DateOnly(2026, 8, 26), null, -10m, "EUR", "debit",
            "Same source text", "Example GmbH", null, null, null, null, false);
        var importer = new FakeImporter(new ParsedBankStatementFile(
            "statement.csv", "statement.csv", new string('A', 64), "CSV", "UTF-8", "Semikolon",
            row.BookingDate, row.BookingDate, null, null, null, "EUR", [row, row with { SourceRowNumber = 3 }], []));
        var service = new BankingService(
            banking,
            accounts,
            importer,
            manualSourceWriter: null!,
            documentArchive: null!, // Preview does not touch the document archive.
            clock: new FakeClock(new DateTimeOffset(2026, 8, 26, 6, 0, 0, TimeSpan.Zero)));

        var preview = await service.PreviewCsvImportAsync(account.Id, "statement.csv");

        Assert.Equal(2, preview.TransactionCount);
        Assert.NotNull(banking.LastHashSet);
        Assert.Equal(2, banking.LastHashSet!.Distinct(StringComparer.Ordinal).Count());
    }


    [Fact]
    public async Task CreateManualStatementAsync_BalancesDoNotReconcile_RejectsBeforeWritingEvidence()
    {
        var account = BankAccount.Create(
            "Geschäftskonto", "Example Bank", "SASD GmbH",
            "DE89370400440532013000", null, "EUR");
        var writer = new RejectIfCalledManualWriter();
        var service = new BankingService(
            new CapturingBankingRepository(),
            new FakeBankAccountRepository(account),
            fileImporter: null!,
            manualSourceWriter: writer,
            documentArchive: null!,
            clock: new FakeClock(new DateTimeOffset(2026, 8, 26, 6, 0, 0, TimeSpan.Zero)));

        var request = new ManualBankStatementRequest(
            account.Id,
            "08/2026",
            new DateOnly(2026, 8, 1),
            new DateOnly(2026, 8, 31),
            OpeningBalance: 100m,
            ClosingBalance: 80m,
            Transactions:
            [
                new ManualBankTransactionRequest(
                    new DateOnly(2026, 8, 15),
                    null,
                    -10m,
                    "debit",
                    "Testbuchung",
                    null,
                    null,
                    null,
                    null,
                    null,
                    false),
            ]);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateManualStatementAsync(request));

        Assert.Contains("Endsaldo", exception.Message);
        Assert.False(writer.WasCalled);
    }

    public static TheoryData<ManualBankStatementRequest, string> InvalidManualStatements
    {
        get
        {
            var accountId = Guid.NewGuid();
            var valid = CreateValidManualRequest(accountId);
            return new TheoryData<ManualBankStatementRequest, string>
            {
                { valid with { PeriodFrom = new DateOnly(2026, 9, 1), PeriodTo = new DateOnly(2026, 8, 31) }, "Beginn" },
                { valid with { Transactions = [valid.Transactions[0] with { BookingDate = new DateOnly(2026, 9, 1) }] }, "außerhalb" },
                { valid with { Transactions = [valid.Transactions[0] with { Amount = 0m }] }, "0,00" },
                { valid with { Transactions = [valid.Transactions[0] with { RawDescription = "  " }] }, "Originaltext" },
                { valid with { Transactions = [] }, "mindestens eine" },
            };
        }
    }

    [Theory]
    [MemberData(nameof(InvalidManualStatements))]
    public async Task CreateManualStatementAsync_InvalidRequest_RejectsBeforeWritingEvidence(
        ManualBankStatementRequest request,
        string expectedMessage)
    {
        var account = BankAccount.Create(
            "Geschäftskonto", "Example Bank", "SASD GmbH",
            "DE89370400440532013000", null, "EUR");
        request = request with { BankAccountId = account.Id };
        var writer = new RejectIfCalledManualWriter();
        var service = CreateValidationService(account, writer);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateManualStatementAsync(request));

        Assert.Contains(expectedMessage, exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(writer.WasCalled);
    }

    [Fact]
    public async Task CreateManualStatementAsync_MatchingBalances_NormalizesDebitAndCreditExactlyOnce()
    {
        var account = BankAccount.Create(
            "Geschäftskonto", "Example Bank", "SASD GmbH",
            "DE89370400440532013000", null, "EUR");
        var writer = new CapturingThrowingManualWriter();
        var service = CreateValidationService(account, writer);
        var request = CreateValidManualRequest(account.Id);

        await Assert.ThrowsAsync<TestBoundaryReachedException>(
            () => service.CreateManualStatementAsync(request));

        Assert.NotNull(writer.Request);
        Assert.Equal([-25m, 10m], writer.Request!.Transactions.Select(item => item.Amount));
        Assert.Equal(["debit", "credit"], writer.Request.Transactions.Select(item => item.Direction));
    }

    private static ManualBankStatementRequest CreateValidManualRequest(Guid accountId)
        => new(
            accountId,
            "08/2026",
            new DateOnly(2026, 8, 1),
            new DateOnly(2026, 8, 31),
            OpeningBalance: 100m,
            ClosingBalance: 85m,
            Transactions:
            [
                new ManualBankTransactionRequest(
                    new DateOnly(2026, 8, 15), null, 25m, "debit", "Synthetic debit",
                    null, null, null, null, null, false),
                new ManualBankTransactionRequest(
                    new DateOnly(2026, 8, 16), null, -10m, "credit", "Synthetic credit",
                    null, null, null, null, null, false),
            ]);

    private static BankingService CreateValidationService(
        BankAccount account,
        IManualBankStatementSourceWriter writer)
        => new(
            new CapturingBankingRepository(),
            new FakeBankAccountRepository(account),
            fileImporter: null!,
            manualSourceWriter: writer,
            documentArchive: null!,
            clock: new FakeClock(new DateTimeOffset(2026, 8, 26, 6, 0, 0, TimeSpan.Zero)));

    private sealed class FakeImporter : IBankStatementFileImporter
    {
        private readonly ParsedBankStatementFile _result;
        public FakeImporter(ParsedBankStatementFile result) => _result = result;
        public Task<ParsedBankStatementFile> ParseAsync(string sourceFilePath, string defaultCurrencyCode, CancellationToken cancellationToken = default)
            => Task.FromResult(_result);
    }

    private sealed class CapturingBankingRepository : IBankingRepository
    {
        public IReadOnlyCollection<string>? LastHashSet { get; private set; }

        public Task<BankStatement?> GetStatementByFileHashAsync(Guid bankAccountId, string fileSha256, CancellationToken cancellationToken = default)
            => Task.FromResult<BankStatement?>(null);

        public Task<IReadOnlySet<string>> GetExistingTransactionHashesAsync(IReadOnlyCollection<string> transactionHashes, CancellationToken cancellationToken = default)
        {
            LastHashSet = transactionHashes.ToArray();
            return Task.FromResult<IReadOnlySet<string>>(new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        }

        public Task<BankStatementPersistenceResult> ImportAsync(BankStatement statement, IReadOnlyList<BankStatementTransactionImport> transactions, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<BankStatementSummary>> SearchStatementsAsync(BankStatementSearchCriteria criteria, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<BankStatementSummary>>([]);

        public Task<BankTransaction?> GetTransactionByIdAsync(int bankTransactionId, CancellationToken cancellationToken = default)
            => Task.FromResult<BankTransaction?>(null);

        public Task<IReadOnlyList<BankTransaction>> SearchTransactionsAsync(BankTransactionSearchCriteria criteria, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<BankTransaction>>([]);
    }

    private sealed class FakeBankAccountRepository : IBankAccountRepository
    {
        private readonly BankAccount _account;
        public FakeBankAccountRepository(BankAccount account) => _account = account;
        public Task AddAsync(BankAccount account, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(BankAccount account, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<BankAccount?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(id == _account.Id ? _account : null);
        public Task<IReadOnlyList<BankAccount>> SearchAsync(string? searchText, bool includeInactive, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<BankAccount>>([_account]);
    }


    private sealed class RejectIfCalledManualWriter : IManualBankStatementSourceWriter
    {
        public bool WasCalled { get; private set; }

        public Task<string> WriteAsync(
            ManualBankStatementRequest request,
            string currencyCode,
            CancellationToken cancellationToken = default)
        {
            WasCalled = true;
            throw new InvalidOperationException("The balance validation should run before evidence is written.");
        }

        public Task DeleteAsync(string filePath, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class CapturingThrowingManualWriter : IManualBankStatementSourceWriter
    {
        public ManualBankStatementRequest? Request { get; private set; }

        public Task<string> WriteAsync(
            ManualBankStatementRequest request,
            string currencyCode,
            CancellationToken cancellationToken = default)
        {
            Request = request;
            throw new TestBoundaryReachedException();
        }

        public Task DeleteAsync(string filePath, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class TestBoundaryReachedException : Exception;

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow) => UtcNow = utcNow;
        public DateTimeOffset UtcNow { get; }
    }
}
