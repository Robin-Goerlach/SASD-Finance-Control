using System.Text;
using Sasd.FinanceControl.Application.Banking;
using Sasd.FinanceControl.Import.Banking;
using Xunit;

namespace Sasd.FinanceControl.Import.Tests;

public sealed class CsvBankStatementFileImporterTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "SasdFinanceCsvTests", Guid.NewGuid().ToString("N"));

    public CsvBankStatementFileImporterTests() => Directory.CreateDirectory(_directory);

    [Fact]
    public async Task ParseAsync_GermanSemicolonExport_ParsesExactAmountsAndFields()
    {
        var path = Path.Combine(_directory, "statement.csv");
        await File.WriteAllTextAsync(path,
            "Buchungstag;Valutadatum;Buchungstext;Verwendungszweck;Beguenstigter/Zahlungspflichtiger;Kontonummer/IBAN;Betrag;Waehrung\n" +
            "25.08.2026;25.08.2026;SEPA Lastschrift;Hosting August;Example GmbH;DE89370400440532013000;-1.234,56;EUR\n" +
            "26.08.2026;;Gutschrift;Erstattung;Example AG;;42,50;EUR\n",
            new UTF8Encoding(false));

        var result = await new CsvBankStatementFileImporter().ParseAsync(path, "EUR");

        Assert.Equal(2, result.Transactions.Count);
        Assert.Equal(-1234.56m, result.Transactions[0].Amount);
        Assert.Equal("debit", result.Transactions[0].Direction);
        Assert.Equal("SEPA Lastschrift | Hosting August", result.Transactions[0].RawDescription);
        Assert.Equal("DE89370400440532013000", result.Transactions[0].CounterpartyIban);
        Assert.Equal(42.50m, result.Transactions[1].Amount);
        Assert.Equal("credit", result.Transactions[1].Direction);
    }

    [Fact]
    public async Task ParseAsync_PositiveAmountWithSollIndicator_NormalizesToNegativeAmount()
    {
        var path = Path.Combine(_directory, "direction.csv");
        await File.WriteAllTextAsync(path,
            "Buchungstag;Verwendungszweck;Betrag;Soll/Haben;Waehrung\n" +
            "26.08.2026;Miete;123,45;Soll;EUR\n",
            new UTF8Encoding(false));

        var result = await new CsvBankStatementFileImporter().ParseAsync(path, "EUR");

        var transaction = Assert.Single(result.Transactions);
        Assert.Equal(-123.45m, transaction.Amount);
        Assert.Equal("debit", transaction.Direction);
        Assert.Contains(result.Warnings, warning => warning.Contains("Vorzeichen", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ParseAsync_MetadataPreambleBeforeHeader_StillDetectsDelimiter()
    {
        var path = Path.Combine(_directory, "preamble.csv");
        await File.WriteAllTextAsync(path,
            "Export erstellt am 26.08.2026\n" +
            "Buchungstag;Verwendungszweck;Betrag;Waehrung\n" +
            "26.08.2026;Hosting;-12,34;EUR\n",
            new UTF8Encoding(false));

        var result = await new CsvBankStatementFileImporter().ParseAsync(path, "EUR");

        var transaction = Assert.Single(result.Transactions);
        Assert.Equal(-12.34m, transaction.Amount);
        Assert.Equal("Hosting", transaction.RawDescription);
    }

    [Fact]
    public async Task ParseAsync_QuotedCommaCsv_KeepsCommaInsideDescription()
    {
        var path = Path.Combine(_directory, "english.csv");
        await File.WriteAllTextAsync(path,
            "Booking Date,Value Date,Description,Counterparty,Amount,Currency\n" +
            "2026-08-25,2026-08-25,\"Hosting, August\",Example Ltd,-12.34,EUR\n");

        var result = await new CsvBankStatementFileImporter().ParseAsync(path, "EUR");

        Assert.Single(result.Transactions);
        Assert.Equal("Hosting, August", result.Transactions[0].RawDescription);
    }

    [Fact]
    public async Task ManualWriter_ThenParser_PreservesManualStatementEvidence()
    {
        var writer = new ManualBankStatementCsvWriter();
        var request = new ManualBankStatementRequest(
            Guid.NewGuid(),
            "08/2026",
            new DateOnly(2026, 8, 1),
            new DateOnly(2026, 8, 31),
            1_000m,
            975m,
            [
                new ManualBankTransactionRequest(
                    new DateOnly(2026, 8, 15),
                    new DateOnly(2026, 8, 15),
                    -25m,
                    "debit",
                    "Telekom Rechnung August",
                    "Telekom Deutschland GmbH",
                    "DE89370400440532013000",
                    null,
                    "E2E-MANUAL-1",
                    null,
                    false),
            ]);

        var path = await writer.WriteAsync(request, "EUR");
        try
        {
            var parsed = await new CsvBankStatementFileImporter().ParseAsync(path, "EUR");

            Assert.Equal("08/2026", parsed.StatementNumber);
            Assert.Equal(1_000m, parsed.OpeningBalance);
            Assert.Equal(975m, parsed.ClosingBalance);
            var transaction = Assert.Single(parsed.Transactions);
            Assert.Equal(-25m, transaction.Amount);
            Assert.Equal("debit", transaction.Direction);
            Assert.Equal("Telekom Deutschland GmbH", transaction.CounterpartyName);
            Assert.Equal("E2E-MANUAL-1", transaction.EndToEndId);
        }
        finally
        {
            await writer.DeleteAsync(path);
        }
    }

    [Fact]
    public async Task ManualWriter_SameContent_ProducesDeterministicEvidenceBytesAndCleansStaging()
    {
        var writer = new ManualBankStatementCsvWriter();
        var request = CreateManualRequest();
        var firstPath = await writer.WriteAsync(request, "EUR");
        var secondPath = await writer.WriteAsync(request, "EUR");
        var firstDirectory = Path.GetDirectoryName(firstPath)!;
        var secondDirectory = Path.GetDirectoryName(secondPath)!;

        try
        {
            Assert.Equal(await File.ReadAllBytesAsync(firstPath), await File.ReadAllBytesAsync(secondPath));
        }
        finally
        {
            await writer.DeleteAsync(firstPath);
            await writer.DeleteAsync(secondPath);
        }

        Assert.False(Directory.Exists(firstDirectory));
        Assert.False(Directory.Exists(secondDirectory));
    }

    [Fact]
    public async Task ManualWriter_PreCancelledWrite_DoesNotLeaveNewStagingDirectory()
    {
        var stagingRoot = Path.Combine(Path.GetTempPath(), "SASD.FinanceControl", "manual-bank-statements");
        var before = Directory.Exists(stagingRoot)
            ? Directory.EnumerateDirectories(stagingRoot).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : [];
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new ManualBankStatementCsvWriter().WriteAsync(CreateManualRequest(), "EUR", cancellation.Token));

        var after = Directory.Exists(stagingRoot)
            ? Directory.EnumerateDirectories(stagingRoot).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : [];
        Assert.Equal(before, after);
    }

    private static ManualBankStatementRequest CreateManualRequest()
        => new(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "08/2026",
            new DateOnly(2026, 8, 1),
            new DateOnly(2026, 8, 31),
            1_000m,
            975m,
            [
                new ManualBankTransactionRequest(
                    new DateOnly(2026, 8, 15), new DateOnly(2026, 8, 15), -25m, "debit",
                    "Synthetic hosting August", "Example GmbH", null, null, "E2E-SYNTHETIC", null, false),
            ]);

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }
}
