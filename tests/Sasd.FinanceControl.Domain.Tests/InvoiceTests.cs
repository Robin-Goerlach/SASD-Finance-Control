using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Domain.Tests;

public sealed class InvoiceTests
{
    [Fact]
    public void Create_OpenInvoice_CalculatesTotalsFromLines()
    {
        var supplierId = Guid.NewGuid();
        var invoice = Invoice.Create(
            "INV-000001",
            supplierId,
            "RE-4711",
            new DateOnly(2026, 8, 26),
            new DateOnly(2026, 9, 9),
            null,
            null,
            InvoiceStatus.Open,
            "eur",
            null,
            [
                InvoiceLine.Create(1, "Hosting", 2m, "Monat", 10m, 19m),
                InvoiceLine.Create(2, "Domain", 1m, "Stück", 5m, 0m),
            ]);

        Assert.Equal("EUR", invoice.CurrencyCode);
        Assert.Equal(25m, invoice.NetAmount);
        Assert.Equal(3.80m, invoice.TaxAmount);
        Assert.Equal(28.80m, invoice.GrossAmount);
    }

    [Fact]
    public void Create_OpenInvoiceWithoutLines_IsRejected()
    {
        var action = () => Invoice.Create(
            "INV-000001",
            Guid.NewGuid(),
            null,
            new DateOnly(2026, 8, 26),
            null,
            null,
            null,
            InvoiceStatus.Open,
            "EUR",
            null,
            []);

        Assert.Throws<ArgumentException>(action);
    }

    [Fact]
    public void Create_DraftWithoutLines_IsAllowed()
    {
        var invoice = Invoice.Create(
            "INV-000001",
            Guid.NewGuid(),
            null,
            new DateOnly(2026, 8, 26),
            null,
            null,
            null,
            InvoiceStatus.Draft,
            "EUR",
            null,
            []);

        Assert.Empty(invoice.Lines);
        Assert.Equal(0m, invoice.GrossAmount);
    }

    [Fact]
    public void InvoiceLine_UsesCommercialCentRounding()
    {
        var line = InvoiceLine.Create(1, "Test", 3m, null, 0.335m, 19m);

        Assert.Equal(1.01m, line.NetAmount);
        Assert.Equal(0.19m, line.TaxAmount);
        Assert.Equal(1.20m, line.GrossAmount);
    }

    [Fact]
    public void Update_PreservesInternalInvoiceIdentity()
    {
        var supplierId = Guid.NewGuid();
        var line = InvoiceLine.Create(1, "Old", 1m, null, 10m, 19m);
        var invoice = Invoice.Create(
            "INV-000001",
            supplierId,
            null,
            new DateOnly(2026, 8, 26),
            null,
            null,
            null,
            InvoiceStatus.Draft,
            "EUR",
            null,
            [line]);
        var id = invoice.Id;

        invoice.Update(
            supplierId,
            "NEW-42",
            new DateOnly(2026, 8, 27),
            null,
            null,
            null,
            InvoiceStatus.Open,
            "EUR",
            "updated",
            [InvoiceLine.Revise(line.Id, 1, "New", 1m, null, 20m, 19m)]);

        Assert.Equal(id, invoice.Id);
        Assert.Equal("INV-000001", invoice.InvoiceNumber);
        Assert.Equal(line.Id, invoice.Lines[0].Id);
        Assert.Equal(23.80m, invoice.GrossAmount);
    }
}
