using Sasd.FinanceControl.Application.Reports;
using Sasd.FinanceControl.Domain.Entities;
using Xunit;

namespace Sasd.FinanceControl.Application.Tests;

public sealed class ReportingServiceTests
{
    [Fact]
    public async Task GetMonthAsync_UsesCalendarMonthAndBuildsAttentionChecks()
    {
        var repository = new FakeReportingRepository
        {
            CashFlow = [new CashFlowSummary("EUR", 3, 100m, 40m, 60m)],
            OpenInvoices =
            [
                new OpenInvoiceReportRow(
                    Guid.NewGuid(), "INV-000001", "SUP-000001 – Telekom", "T-4711",
                    new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 10), InvoiceStatus.Open,
                    "EUR", 119m, 50m, 69m, true),
            ],
            UnresolvedTransactions =
            [
                new UnresolvedBankTransactionReportRow(
                    7, new DateOnly(2026, 8, 20), "Geschäftskonto", "EUR", -20m,
                    "debit", "Unbekannt", "Noch zu klären"),
            ],
            FixedCosts =
            [
                new FixedCostReportRow(
                    Guid.NewGuid(), "CON-000001", "SUP-000002 – Provider", "Hosting",
                    ContractPaymentFrequency.Monthly, "EUR", 50m, 50m, 600m),
            ],
            ContractDeadlines =
            [
                new ContractDeadlineReportRow(
                    Guid.NewGuid(), "CON-000002", "SUP-000003 – Vermieter", "Büro",
                    new DateOnly(2026, 8, 31), 30, ContractStatus.Active),
            ],
            UnallocatedCosts = [new UnallocatedInvoiceCostSummary("EUR", 1, 100m)],
        };

        var service = new ReportingService(repository);
        var result = await service.GetMonthAsync(new DateOnly(2026, 8, 17));

        Assert.Equal(new DateOnly(2026, 8, 1), result.Period.From);
        Assert.Equal(new DateOnly(2026, 8, 31), result.Period.To);
        Assert.Equal(result.Period, repository.LastPeriod!);
        Assert.Equal(result.Period.To, repository.LastAsOf);
        Assert.True(result.MonthlyControl.RequiresAttention);

        var eur = Assert.Single(result.MonthlyControl.CurrencySummaries);
        Assert.Equal("EUR", eur.CurrencyCode);
        Assert.Equal(100m, eur.Inflow);
        Assert.Equal(40m, eur.Outflow);
        Assert.Equal(60m, eur.NetCashFlow);
        Assert.Equal(1, eur.OpenInvoiceCount);
        Assert.Equal(1, eur.OverdueInvoiceCount);
        Assert.Equal(69m, eur.OutstandingInvoiceAmount);
        Assert.Equal(1, eur.UnresolvedTransactionCount);
        Assert.Equal(20m, eur.UnresolvedTransactionAmount);
        Assert.Equal(1, eur.UnallocatedInvoiceLineCount);
        Assert.Equal(100m, eur.UnallocatedNetAmount);
        Assert.Equal(50m, eur.MonthlyFixedCostEquivalent);

        Assert.Contains(result.MonthlyControl.Checks, item => item.Name == "Ungeklärte Zahlungen" && item.Status == MonthlyControlCheckStatus.Attention);
        Assert.Contains(result.MonthlyControl.Checks, item => item.Name == "Überfällige Rechnungen" && item.Status == MonthlyControlCheckStatus.Attention);
        Assert.Contains(result.MonthlyControl.Checks, item => item.Name == "Vertragsfristen" && item.Status == MonthlyControlCheckStatus.Attention);
    }

    [Fact]
    public async Task GetMonthAsync_KeepsCurrenciesSeparate()
    {
        var repository = new FakeReportingRepository
        {
            CashFlow =
            [
                new CashFlowSummary("EUR", 1, 0m, 100m, -100m),
                new CashFlowSummary("USD", 1, 250m, 0m, 250m),
            ],
            OpenInvoices =
            [
                new OpenInvoiceReportRow(
                    Guid.NewGuid(), "INV-USD", "Supplier", null,
                    new DateOnly(2026, 8, 1), null, InvoiceStatus.Open,
                    "USD", 80m, 0m, 80m, false),
            ],
            FixedCosts =
            [
                new FixedCostReportRow(
                    Guid.NewGuid(), "CON-EUR", "Supplier", "Hosting",
                    ContractPaymentFrequency.Monthly, "EUR", 10m, 10m, 120m),
            ],
        };

        var service = new ReportingService(repository);
        var result = await service.GetMonthAsync(new DateOnly(2026, 8, 1));

        Assert.Equal(2, result.MonthlyControl.CurrencySummaries.Count);
        var eur = result.MonthlyControl.CurrencySummaries.Single(item => item.CurrencyCode == "EUR");
        var usd = result.MonthlyControl.CurrencySummaries.Single(item => item.CurrencyCode == "USD");

        Assert.Equal(100m, eur.Outflow);
        Assert.Equal(10m, eur.MonthlyFixedCostEquivalent);
        Assert.Equal(0m, eur.OutstandingInvoiceAmount);
        Assert.Equal(250m, usd.Inflow);
        Assert.Equal(80m, usd.OutstandingInvoiceAmount);
        Assert.Equal(0m, usd.MonthlyFixedCostEquivalent);
        Assert.Contains(result.MonthlyControl.Checks, item => item.Name == "Mehrere Währungen");
    }

    [Fact]
    public async Task GetMonthAsync_WithNoTransactions_ProducesInformationInsteadOfFalseFailure()
    {
        var service = new ReportingService(new FakeReportingRepository());

        var result = await service.GetMonthAsync(new DateOnly(2026, 2, 1));

        Assert.Equal(new DateOnly(2026, 2, 28), result.Period.To);
        var bankCheck = result.MonthlyControl.Checks.Single(item => item.Name == "Bankbewegungen vorhanden");
        Assert.Equal(MonthlyControlCheckStatus.Information, bankCheck.Status);
        Assert.False(result.MonthlyControl.RequiresAttention);
    }

    private sealed class FakeReportingRepository : IReportingRepository
    {
        public ReportingPeriod? LastPeriod { get; private set; }
        public DateOnly? LastAsOf { get; private set; }

        public IReadOnlyList<CashFlowSummary> CashFlow { get; init; } = Array.Empty<CashFlowSummary>();
        public IReadOnlyList<CostBreakdownRow> SupplierCosts { get; init; } = Array.Empty<CostBreakdownRow>();
        public IReadOnlyList<CostBreakdownRow> CategoryCosts { get; init; } = Array.Empty<CostBreakdownRow>();
        public IReadOnlyList<CostBreakdownRow> ProjectCosts { get; init; } = Array.Empty<CostBreakdownRow>();
        public IReadOnlyList<CostBreakdownRow> CostCenterCosts { get; init; } = Array.Empty<CostBreakdownRow>();
        public IReadOnlyList<OpenInvoiceReportRow> OpenInvoices { get; init; } = Array.Empty<OpenInvoiceReportRow>();
        public IReadOnlyList<UnresolvedBankTransactionReportRow> UnresolvedTransactions { get; init; } = Array.Empty<UnresolvedBankTransactionReportRow>();
        public IReadOnlyList<ContractDeadlineReportRow> ContractDeadlines { get; init; } = Array.Empty<ContractDeadlineReportRow>();
        public IReadOnlyList<FixedCostReportRow> FixedCosts { get; init; } = Array.Empty<FixedCostReportRow>();
        public IReadOnlyList<UnallocatedInvoiceCostSummary> UnallocatedCosts { get; init; } = Array.Empty<UnallocatedInvoiceCostSummary>();

        public Task<IReadOnlyList<CashFlowSummary>> GetCashFlowAsync(ReportingPeriod period, CancellationToken cancellationToken = default)
        {
            LastPeriod = period;
            return Task.FromResult(CashFlow);
        }

        public Task<IReadOnlyList<CostBreakdownRow>> GetSupplierCostsAsync(ReportingPeriod period, CancellationToken cancellationToken = default)
        {
            LastPeriod = period;
            return Task.FromResult(SupplierCosts);
        }

        public Task<IReadOnlyList<CostBreakdownRow>> GetCategoryCostsAsync(ReportingPeriod period, CancellationToken cancellationToken = default)
        {
            LastPeriod = period;
            return Task.FromResult(CategoryCosts);
        }

        public Task<IReadOnlyList<CostBreakdownRow>> GetProjectCostsAsync(ReportingPeriod period, CancellationToken cancellationToken = default)
        {
            LastPeriod = period;
            return Task.FromResult(ProjectCosts);
        }

        public Task<IReadOnlyList<CostBreakdownRow>> GetCostCenterCostsAsync(ReportingPeriod period, CancellationToken cancellationToken = default)
        {
            LastPeriod = period;
            return Task.FromResult(CostCenterCosts);
        }

        public Task<IReadOnlyList<OpenInvoiceReportRow>> GetOpenInvoicesAsync(DateOnly asOf, CancellationToken cancellationToken = default)
        {
            LastAsOf = asOf;
            return Task.FromResult(OpenInvoices);
        }

        public Task<IReadOnlyList<UnresolvedBankTransactionReportRow>> GetUnresolvedTransactionsAsync(ReportingPeriod period, CancellationToken cancellationToken = default)
        {
            LastPeriod = period;
            return Task.FromResult(UnresolvedTransactions);
        }

        public Task<IReadOnlyList<ContractDeadlineReportRow>> GetContractDeadlinesAsync(ReportingPeriod period, CancellationToken cancellationToken = default)
        {
            LastPeriod = period;
            return Task.FromResult(ContractDeadlines);
        }

        public Task<IReadOnlyList<FixedCostReportRow>> GetFixedCostsAsync(DateOnly asOf, CancellationToken cancellationToken = default)
        {
            LastAsOf = asOf;
            return Task.FromResult(FixedCosts);
        }

        public Task<IReadOnlyList<UnallocatedInvoiceCostSummary>> GetUnallocatedInvoiceCostsAsync(DateOnly asOf, CancellationToken cancellationToken = default)
        {
            LastAsOf = asOf;
            return Task.FromResult(UnallocatedCosts);
        }
    }
}
