using System.Globalization;

namespace Sasd.FinanceControl.Application.Reports;

/// <summary>
/// Builds read-only finance reports and an operational monthly-control view from
/// already persisted Finance Control data.
/// </summary>
/// <remarks>
/// The service deliberately does not create accounting postings or lock a
/// period. It summarizes the immutable banking source and the explicit business
/// relations created in earlier milestones.
/// </remarks>
public sealed class ReportingService
{
    private readonly IReportingRepository _repository;

    /// <summary>Initializes the reporting use-case service.</summary>
    public ReportingService(IReportingRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    /// <summary>
    /// Builds all Milestone 10 reports for the calendar month containing
    /// <paramref name="month"/>.
    /// </summary>
    public async Task<ReportingSnapshot> GetMonthAsync(
        DateOnly month,
        CancellationToken cancellationToken = default)
    {
        var firstDay = new DateOnly(month.Year, month.Month, 1);
        var lastDay = firstDay.AddMonths(1).AddDays(-1);
        var period = new ReportingPeriod(firstDay, lastDay);

        // The first implementation intentionally executes the read models in a
        // straightforward order. This keeps failure diagnosis simple and avoids
        // creating simultaneous SQLite readers purely for UI latency. We can
        // optimize later after measuring real data volumes.
        var cashFlow = await _repository.GetCashFlowAsync(period, cancellationToken).ConfigureAwait(false);
        var openInvoices = await _repository.GetOpenInvoicesAsync(lastDay, cancellationToken).ConfigureAwait(false);
        var unresolved = await _repository.GetUnresolvedTransactionsAsync(period, cancellationToken).ConfigureAwait(false);
        var fixedCosts = await _repository.GetFixedCostsAsync(lastDay, cancellationToken).ConfigureAwait(false);
        var deadlines = await _repository.GetContractDeadlinesAsync(period, cancellationToken).ConfigureAwait(false);
        var supplierCosts = await _repository.GetSupplierCostsAsync(period, cancellationToken).ConfigureAwait(false);
        var categoryCosts = await _repository.GetCategoryCostsAsync(period, cancellationToken).ConfigureAwait(false);
        var projectCosts = await _repository.GetProjectCostsAsync(period, cancellationToken).ConfigureAwait(false);
        var costCenterCosts = await _repository.GetCostCenterCostsAsync(period, cancellationToken).ConfigureAwait(false);
        var unallocatedCosts = await _repository.GetUnallocatedInvoiceCostsAsync(lastDay, cancellationToken).ConfigureAwait(false);

        var monthlyControl = BuildMonthlyControl(
            period,
            cashFlow,
            openInvoices,
            unresolved,
            fixedCosts,
            deadlines,
            unallocatedCosts);

        return new ReportingSnapshot(
            period,
            cashFlow,
            openInvoices,
            unresolved,
            fixedCosts,
            deadlines,
            supplierCosts,
            categoryCosts,
            projectCosts,
            costCenterCosts,
            unallocatedCosts,
            monthlyControl);
    }

    internal static MonthlyControlSummary BuildMonthlyControl(
        ReportingPeriod period,
        IReadOnlyList<CashFlowSummary> cashFlow,
        IReadOnlyList<OpenInvoiceReportRow> openInvoices,
        IReadOnlyList<UnresolvedBankTransactionReportRow> unresolvedTransactions,
        IReadOnlyList<FixedCostReportRow> fixedCosts,
        IReadOnlyList<ContractDeadlineReportRow> contractDeadlines,
        IReadOnlyList<UnallocatedInvoiceCostSummary> unallocatedCosts)
    {
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(cashFlow);
        ArgumentNullException.ThrowIfNull(openInvoices);
        ArgumentNullException.ThrowIfNull(unresolvedTransactions);
        ArgumentNullException.ThrowIfNull(fixedCosts);
        ArgumentNullException.ThrowIfNull(contractDeadlines);
        ArgumentNullException.ThrowIfNull(unallocatedCosts);

        if (period.To < period.From)
        {
            throw new ArgumentException("The reporting period end cannot be before its start.", nameof(period));
        }

        var currencies = cashFlow.Select(item => item.CurrencyCode)
            .Concat(openInvoices.Select(item => item.CurrencyCode))
            .Concat(unresolvedTransactions.Select(item => item.CurrencyCode))
            .Concat(fixedCosts.Select(item => item.CurrencyCode))
            .Concat(unallocatedCosts.Select(item => item.CurrencyCode))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(code => code, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var currencySummaries = currencies
            .Select(currency => BuildCurrencySummary(
                currency,
                cashFlow,
                openInvoices,
                unresolvedTransactions,
                fixedCosts,
                unallocatedCosts))
            .ToArray();

        var checks = new List<MonthlyControlCheck>();
        var transactionCount = cashFlow.Sum(item => item.TransactionCount);
        checks.Add(new MonthlyControlCheck(
            "Bankbewegungen vorhanden",
            transactionCount > 0 ? MonthlyControlCheckStatus.Ok : MonthlyControlCheckStatus.Information,
            transactionCount > 0
                ? $"{transactionCount:N0} Bankbewegungen im ausgewählten Monat."
                : "Für den ausgewählten Monat sind keine Bankbewegungen vorhanden. Das kann korrekt sein, sollte aber bei erwarteter Kontobewegung geprüft werden."));

        checks.Add(new MonthlyControlCheck(
            "Ungeklärte Zahlungen",
            unresolvedTransactions.Count == 0 ? MonthlyControlCheckStatus.Ok : MonthlyControlCheckStatus.Attention,
            unresolvedTransactions.Count == 0
                ? "Alle Bankbewegungen des Monats sind fachlich geklärt oder bewusst als nicht relevant markiert."
                : $"{unresolvedTransactions.Count:N0} Bankbewegungen benötigen noch eine fachliche Klärung."));

        var overdueInvoices = openInvoices.Where(item => item.IsOverdue).ToArray();
        checks.Add(new MonthlyControlCheck(
            "Überfällige Rechnungen",
            overdueInvoices.Length == 0 ? MonthlyControlCheckStatus.Ok : MonthlyControlCheckStatus.Attention,
            overdueInvoices.Length == 0
                ? "Zum Monatsende sind keine erfassten offenen Rechnungen überfällig."
                : $"{overdueInvoices.Length:N0} offene Rechnungen sind zum Monatsende überfällig."));

        var unallocatedLineCount = unallocatedCosts.Sum(item => item.InvoiceLineCount);
        checks.Add(new MonthlyControlCheck(
            "Projekt-/Kostenstellen-Zuordnung",
            unallocatedLineCount == 0 ? MonthlyControlCheckStatus.Ok : MonthlyControlCheckStatus.Attention,
            unallocatedLineCount == 0
                ? "Alle berücksichtigten Rechnungspositionen sind vollständig Projekten und/oder Kostenstellen zugeordnet."
                : $"{unallocatedLineCount:N0} Rechnungspositionen enthalten noch nicht zugeordnete Nettokosten."));

        checks.Add(new MonthlyControlCheck(
            "Vertragsfristen",
            contractDeadlines.Count == 0 ? MonthlyControlCheckStatus.Ok : MonthlyControlCheckStatus.Attention,
            contractDeadlines.Count == 0
                ? "Im ausgewählten Monat liegt keine erfasste Kündigungsfrist."
                : $"{contractDeadlines.Count:N0} Vertragsfristen liegen im ausgewählten Monat und sollten geprüft werden."));

        checks.Add(new MonthlyControlCheck(
            "Fixkosten-Projektion",
            MonthlyControlCheckStatus.Information,
            fixedCosts.Count == 0
                ? "Es sind zum Monatsende keine wiederkehrenden Fixkosten mit belastbarer Zahlungserwartung hinterlegt."
                : $"{fixedCosts.Count:N0} wiederkehrende Vertragspositionen fließen in die Fixkosten-Projektion ein."));

        if (currencies.Length > 1)
        {
            checks.Add(new MonthlyControlCheck(
                "Mehrere Währungen",
                MonthlyControlCheckStatus.Information,
                "Beträge werden bewusst je Währung getrennt ausgewiesen. Finance Control bildet ohne Wechselkursquelle keine künstliche Gesamtsumme."));
        }

        return new MonthlyControlSummary(checks, currencySummaries);
    }

    private static MonthlyControlCurrencySummary BuildCurrencySummary(
        string currency,
        IReadOnlyList<CashFlowSummary> cashFlow,
        IReadOnlyList<OpenInvoiceReportRow> openInvoices,
        IReadOnlyList<UnresolvedBankTransactionReportRow> unresolvedTransactions,
        IReadOnlyList<FixedCostReportRow> fixedCosts,
        IReadOnlyList<UnallocatedInvoiceCostSummary> unallocatedCosts)
    {
        var cash = cashFlow.FirstOrDefault(item => SameCurrency(item.CurrencyCode, currency));
        var invoices = openInvoices.Where(item => SameCurrency(item.CurrencyCode, currency)).ToArray();
        var unresolved = unresolvedTransactions.Where(item => SameCurrency(item.CurrencyCode, currency)).ToArray();
        var allocation = unallocatedCosts.FirstOrDefault(item => SameCurrency(item.CurrencyCode, currency));

        return new MonthlyControlCurrencySummary(
            currency.ToUpperInvariant(),
            cash?.Inflow ?? 0m,
            cash?.Outflow ?? 0m,
            cash?.NetAmount ?? 0m,
            invoices.Length,
            invoices.Count(item => item.IsOverdue),
            invoices.Sum(item => item.OutstandingAmount),
            unresolved.Length,
            unresolved.Sum(item => Math.Abs(item.Amount)),
            allocation?.InvoiceLineCount ?? 0,
            allocation?.RemainingNetAmount ?? 0m,
            fixedCosts.Where(item => SameCurrency(item.CurrencyCode, currency)).Sum(item => item.MonthlyEquivalent));
    }

    private static bool SameCurrency(string left, string right)
        => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    /// <summary>Formats a collection of currency amounts for control messages.</summary>
    internal static string FormatAmounts(IEnumerable<(string Currency, decimal Amount)> amounts)
        => string.Join(
            ", ",
            amounts
                .OrderBy(item => item.Currency, StringComparer.OrdinalIgnoreCase)
                .Select(item => $"{item.Amount.ToString("N2", CultureInfo.CurrentCulture)} {item.Currency}"));
}
