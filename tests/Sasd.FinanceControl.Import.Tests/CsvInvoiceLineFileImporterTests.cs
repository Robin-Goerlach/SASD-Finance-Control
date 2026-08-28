using System.Text;
using Sasd.FinanceControl.Import.Invoices;
using Xunit;

namespace Sasd.FinanceControl.Import.Tests;

/// <summary>
/// Regression tests for the Milestone 13 invoice-line CSV adapter.
/// </summary>
public sealed class CsvInvoiceLineFileImporterTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "SasdFinanceInvoiceCsvTests",
        Guid.NewGuid().ToString("N"));

    public CsvInvoiceLineFileImporterTests()
        => Directory.CreateDirectory(_directory);

    [Fact]
    public async Task ParseAsync_GermanSemicolonFile_ParsesAndCalculatesRows()
    {
        var path = Path.Combine(_directory, "rechnung.csv");
        await File.WriteAllTextAsync(
            path,
            "Beschreibung;Menge;Einheit;Einzelpreis Netto;USt. %\n"
            + "Hosting August;1;Monat;1.234,56;19\n"
            + "Domain;2;Stück;12,50;19\n",
            new UTF8Encoding(false));

        var preview = await new CsvInvoiceLineFileImporter().ParseAsync(path);

        Assert.True(preview.CanImport);
        Assert.Empty(preview.Issues);
        Assert.Equal(2, preview.Rows.Count);
        Assert.Equal(1234.56m, preview.Rows[0].Line.UnitPriceNet);
        Assert.Equal(234.57m, preview.Rows[0].TaxAmount);
        Assert.Equal(1469.13m, preview.Rows[0].GrossAmount);
        Assert.Equal(1498.88m, preview.GrossAmount);
    }

    [Fact]
    public async Task ParseAsync_EnglishQuotedCommaFile_PreservesDescriptionComma()
    {
        var path = Path.Combine(_directory, "invoice.csv");
        await File.WriteAllTextAsync(
            path,
            "Description,Quantity,Unit,Unit Price Net,VAT Rate\n"
            + "\"Consulting, August\",2,hour,125.50,19\n");

        var preview = await new CsvInvoiceLineFileImporter().ParseAsync(path);

        var row = Assert.Single(preview.Rows);
        Assert.True(preview.CanImport);
        Assert.Equal("Consulting, August", row.Line.Description);
        Assert.Equal(2m, row.Line.Quantity);
        Assert.Equal(125.50m, row.Line.UnitPriceNet);
    }

    [Fact]
    public async Task ParseAsync_MetadataPreambleBeforeHeader_FindsActualHeader()
    {
        var path = Path.Combine(_directory, "preamble.csv");
        await File.WriteAllTextAsync(
            path,
            "Export, erzeugt am 28.08.2026\n"
            + "Beschreibung;Menge;Einheit;Nettopreis;Steuersatz\n"
            + "Wartung;1;Monat;99,00;19\n");

        var preview = await new CsvInvoiceLineFileImporter().ParseAsync(path);

        Assert.True(preview.CanImport);
        Assert.Single(preview.Rows);
        Assert.Equal(3, preview.Rows[0].SourceRowNumber);
    }

    [Fact]
    public async Task ParseAsync_InvalidRow_ReportsSourceLineAndBlocksWholePreview()
    {
        var path = Path.Combine(_directory, "invalid.csv");
        await File.WriteAllTextAsync(
            path,
            "Beschreibung;Menge;Einheit;Einzelpreis Netto;USt. %\n"
            + "Korrekte Position;1;Stück;10,00;19\n"
            + "Defekte Position;NULL;Stück;20,00;19\n");

        var preview = await new CsvInvoiceLineFileImporter().ParseAsync(path);

        Assert.False(preview.CanImport);
        Assert.Single(preview.Rows);
        var issue = Assert.Single(preview.Issues);
        Assert.Equal(3, issue.SourceRowNumber);
        Assert.Contains("Menge", issue.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ParseAsync_MissingMandatoryHeader_ThrowsClearFormatError()
    {
        var path = Path.Combine(_directory, "wrong-format.csv");
        await File.WriteAllTextAsync(
            path,
            "Beschreibung;Menge;Einheit;Preis\n"
            + "Hosting;1;Monat;10,00\n");

        var exception = await Assert.ThrowsAsync<InvalidDataException>(
            () => new CsvInvoiceLineFileImporter().ParseAsync(path));

        Assert.Contains("Kopfzeile", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
