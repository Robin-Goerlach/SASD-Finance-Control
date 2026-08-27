using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.Reports;
using Sasd.FinanceControl.App.Services;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Reports;

/// <summary>
/// Milestone 10 workspace for monthly control and read-only financial reports.
/// </summary>
/// <remarks>
/// The view never edits banking or accounting data. It presents calculations
/// supplied by <see cref="ReportingService"/> and keeps currencies separated so
/// no misleading cross-currency total is displayed without an exchange-rate
/// source.
/// </remarks>
public sealed class ReportsView : UserControl
{
    private readonly ReportingService _reportingService;
    private readonly IUserNotificationService _notifications;
    private readonly ILogger<ReportsView> _logger;
    private readonly CancellationTokenSource _lifetime = new();

    private readonly DateTimePicker _monthPicker = new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "MMMM yyyy",
        ShowUpDown = true,
        Width = 145,
    };

    private readonly Button _previousMonthButton = new() { Text = "◀", AutoSize = true };
    private readonly Button _nextMonthButton = new() { Text = "▶", AutoSize = true };
    private readonly Button _currentMonthButton = new() { Text = "Aktueller Monat", AutoSize = true };
    private readonly Button _refreshButton = new() { Text = "Aktualisieren", AutoSize = true };
    private readonly Label _statusLabel = new() { AutoSize = true, Padding = new Padding(8, 6, 0, 0) };

    private readonly Label _controlHeadline = new() { AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont ?? Control.DefaultFont, FontStyle.Bold) };
    private readonly DataGridView _controlChecksGrid = CreateReadOnlyGrid();
    private readonly DataGridView _controlCurrencyGrid = CreateReadOnlyGrid();
    private readonly DataGridView _openInvoicesGrid = CreateReadOnlyGrid();
    private readonly DataGridView _unresolvedGrid = CreateReadOnlyGrid();
    private readonly DataGridView _fixedCostsGrid = CreateReadOnlyGrid();
    private readonly DataGridView _deadlinesGrid = CreateReadOnlyGrid();
    private readonly DataGridView _supplierCostsGrid = CreateReadOnlyGrid();
    private readonly DataGridView _categoryCostsGrid = CreateReadOnlyGrid();
    private readonly DataGridView _projectCostsGrid = CreateReadOnlyGrid();
    private readonly DataGridView _costCenterCostsGrid = CreateReadOnlyGrid();

    /// <summary>Initializes the reporting workspace.</summary>
    public ReportsView(
        ReportingService reportingService,
        IUserNotificationService notifications,
        ILogger<ReportsView> logger)
    {
        _reportingService = reportingService ?? throw new ArgumentNullException(nameof(reportingService));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        Dock = DockStyle.Fill;
        AutoScaleMode = AutoScaleMode.Dpi;
        _monthPicker.Value = DateTime.Today;

        ConfigureColumns();
        BuildUi();
        WireEvents();
        _ = LoadAsync();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        base.Dispose(disposing);
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        root.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(1150, 0),
            Text =
                "Milestone 10: Berichte werden ausschließlich aus vorhandenen Finanzdaten abgeleitet. " +
                "Der Kontoauszug bleibt die Wahrheit für tatsächliche Geldbewegungen. Lieferanten-/Kategorie-Kosten basieren auf Bankabflüssen; " +
                "Projekt-/Kostenstellen-Kosten basieren auf zugeordneten Netto-Rechnungspositionen. Währungen werden niemals ungeprüft addiert.",
            Margin = new Padding(0, 0, 0, 8),
        }, 0, 0);

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Padding = new Padding(0, 0, 0, 8),
        };
        toolbar.Controls.Add(new Label { Text = "Monat:", AutoSize = true, Padding = new Padding(0, 6, 4, 0) });
        toolbar.Controls.Add(_previousMonthButton);
        toolbar.Controls.Add(_monthPicker);
        toolbar.Controls.Add(_nextMonthButton);
        toolbar.Controls.Add(_currentMonthButton);
        toolbar.Controls.Add(_refreshButton);
        toolbar.Controls.Add(_statusLabel);
        root.Controls.Add(toolbar, 0, 1);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(CreateMonthlyControlTab());
        tabs.TabPages.Add(CreateOpenInvoicesTab());
        tabs.TabPages.Add(CreateUnresolvedTab());
        tabs.TabPages.Add(CreateContractsTab());
        tabs.TabPages.Add(CreateCostAnalysisTab());
        root.Controls.Add(tabs, 0, 2);

        Controls.Add(root);
    }

    private TabPage CreateMonthlyControlTab()
    {
        var page = new TabPage("Monatskontrolle");
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(8),
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 48F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 52F));

        _controlHeadline.Margin = new Padding(0, 0, 0, 8);
        layout.Controls.Add(_controlHeadline, 0, 0);
        layout.Controls.Add(_controlChecksGrid, 0, 1);
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Finanzielle Übersicht je Währung (keine währungsübergreifende Summierung)",
            Margin = new Padding(0, 8, 0, 6),
            Font = new Font(Font, FontStyle.Bold),
        }, 0, 2);
        layout.Controls.Add(_controlCurrencyGrid, 0, 3);
        page.Controls.Add(layout);
        return page;
    }

    private TabPage CreateOpenInvoicesTab()
    {
        var page = new TabPage("Offene Rechnungen");
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Offener Betrag zum Monatsende, abgeleitet aus Rechnungssumme minus aktiven Zahlungsallokationen zu bis dahin gebuchten Banktransaktionen.",
            Margin = new Padding(0, 0, 0, 8),
        }, 0, 0);
        layout.Controls.Add(_openInvoicesGrid, 0, 1);
        page.Controls.Add(layout);
        return page;
    }

    private TabPage CreateUnresolvedTab()
    {
        var page = new TabPage("Ungeklärte Zahlungen");
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Bankbewegungen des Monats ohne abgeschlossene fachliche Zuordnung. Die Quelldaten selbst bleiben unverändert.",
            Margin = new Padding(0, 0, 0, 8),
        }, 0, 0);
        layout.Controls.Add(_unresolvedGrid, 0, 1);
        page.Controls.Add(layout);
        return page;
    }

    private TabPage CreateContractsTab()
    {
        var page = new TabPage("Fixkosten & Vertragsfristen");

        // A TableLayoutPanel is used instead of a SplitContainer here on
        // purpose. Earlier milestones showed that setting SplitterDistance
        // before WinForms has established the final control size can throw at
        // runtime on some DPI/window configurations. The two equal rows are
        // deterministic and need no construction-time pixel assumptions.
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        layout.Controls.Add(CreateGridGroup(
            "Wiederkehrende Fixkosten",
            "Aktive bzw. gekündigte, aber noch laufende Verträge. Monatliche Vergleichswerte werden aus der Vertragsfrequenz normalisiert.",
            _fixedCostsGrid), 0, 0);
        layout.Controls.Add(CreateGridGroup(
            "Kündigungsfristen im ausgewählten Monat",
            "Fristen werden aus den gepflegten Vertragsdaten gelesen und sind keine automatisch ermittelten Rechtsfristen.",
            _deadlinesGrid), 0, 1);

        page.Controls.Add(layout);
        return page;
    }

    private TabPage CreateCostAnalysisTab()
    {
        var page = new TabPage("Kostenanalyse");
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(8) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(1100, 0),
            Text =
                "Lieferant und Kategorie: tatsächliche Bankabflüsse im Monat. Projekt und Kostenstelle: zugeordnete Netto-Rechnungskosten nach Rechnungsdatum. " +
                "Projekt und Kostenstelle sind parallele Dimensionen; ihre Summen dürfen nicht miteinander addiert werden.",
            Margin = new Padding(0, 0, 0, 8),
        }, 0, 0);

        var dimensions = new TabControl { Dock = DockStyle.Fill };
        dimensions.TabPages.Add(CreateSimpleGridTab("Lieferant", _supplierCostsGrid));
        dimensions.TabPages.Add(CreateSimpleGridTab("Kategorie", _categoryCostsGrid));
        dimensions.TabPages.Add(CreateSimpleGridTab("Projekt", _projectCostsGrid));
        dimensions.TabPages.Add(CreateSimpleGridTab("Kostenstelle", _costCenterCostsGrid));
        root.Controls.Add(dimensions, 0, 1);
        page.Controls.Add(root);
        return page;
    }

    private static Control CreateGridGroup(string title, string description, DataGridView grid)
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(8) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.Controls.Add(new Label
        {
            AutoSize = true,
            Text = title + Environment.NewLine + description,
            Margin = new Padding(0, 0, 0, 6),
        }, 0, 0);
        root.Controls.Add(grid, 0, 1);
        return root;
    }

    private static TabPage CreateSimpleGridTab(string title, DataGridView grid)
    {
        var page = new TabPage(title);
        page.Controls.Add(grid);
        return page;
    }

    private void WireEvents()
    {
        _previousMonthButton.Click += async (_, _) =>
        {
            _monthPicker.Value = _monthPicker.Value.AddMonths(-1);
            await LoadAsync();
        };
        _nextMonthButton.Click += async (_, _) =>
        {
            _monthPicker.Value = _monthPicker.Value.AddMonths(1);
            await LoadAsync();
        };
        _currentMonthButton.Click += async (_, _) =>
        {
            _monthPicker.Value = DateTime.Today;
            await LoadAsync();
        };
        _refreshButton.Click += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            SetBusy(true);
            var selectedMonth = new DateOnly(_monthPicker.Value.Year, _monthPicker.Value.Month, 1);
            var snapshot = await _reportingService.GetMonthAsync(selectedMonth, _lifetime.Token);
            BindSnapshot(snapshot);
            _statusLabel.Text = $"Stand: {snapshot.Period.To:dd.MM.yyyy}";
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Milestone 10 reports could not be loaded.");
            _notifications.ShowError(
                "Berichte",
                "Die Berichte konnten nicht geladen werden." + Environment.NewLine + exception.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void BindSnapshot(ReportingSnapshot snapshot)
    {
        _controlHeadline.Text = snapshot.MonthlyControl.RequiresAttention
            ? $"Monatskontrolle {snapshot.Period.From:MMMM yyyy}: Prüfpunkte offen"
            : $"Monatskontrolle {snapshot.Period.From:MMMM yyyy}: keine Warnpunkte";

        _controlChecksGrid.DataSource = snapshot.MonthlyControl.Checks
            .Select(item => new ControlCheckRow(StatusText(item.Status), item.Name, item.Details))
            .ToArray();

        _controlCurrencyGrid.DataSource = snapshot.MonthlyControl.CurrencySummaries
            .Select(item => new CurrencySummaryRow(
                item.CurrencyCode,
                item.Inflow,
                item.Outflow,
                item.NetCashFlow,
                item.OpenInvoiceCount,
                item.OverdueInvoiceCount,
                item.OutstandingInvoiceAmount,
                item.UnresolvedTransactionCount,
                item.UnresolvedTransactionAmount,
                item.UnallocatedInvoiceLineCount,
                item.UnallocatedNetAmount,
                item.MonthlyFixedCostEquivalent))
            .ToArray();

        _openInvoicesGrid.DataSource = snapshot.OpenInvoices
            .Select(item => new OpenInvoiceRow(
                item.InvoiceNumber,
                item.SupplierDisplayName,
                item.ExternalInvoiceNumber ?? string.Empty,
                item.InvoiceDate,
                item.DueDate,
                InvoiceStatusText(item.InvoiceStatus),
                item.CurrencyCode,
                item.GrossAmount,
                item.PaidAmount,
                item.OutstandingAmount,
                item.IsOverdue ? "Ja" : "Nein"))
            .ToArray();

        _unresolvedGrid.DataSource = snapshot.UnresolvedTransactions
            .Select(item => new UnresolvedRow(
                item.BookingDate,
                item.BankAccountDisplayName,
                item.CounterpartyName ?? string.Empty,
                item.RawDescription,
                item.Direction == "debit" ? "Abgang" : "Eingang",
                item.Amount,
                item.CurrencyCode))
            .ToArray();

        _fixedCostsGrid.DataSource = snapshot.FixedCosts
            .Select(item => new FixedCostRow(
                item.ContractNumber,
                item.SupplierDisplayName,
                item.Title,
                FrequencyText(item.PaymentFrequency),
                item.ExpectedPaymentAmount,
                item.MonthlyEquivalent,
                item.AnnualEquivalent,
                item.CurrencyCode))
            .ToArray();

        _deadlinesGrid.DataSource = snapshot.ContractDeadlines
            .Select(item => new DeadlineRow(
                item.Deadline,
                item.ContractNumber,
                item.SupplierDisplayName,
                item.Title,
                ContractStatusText(item.Status)))
            .ToArray();

        BindCosts(_supplierCostsGrid, snapshot.SupplierCosts);
        BindCosts(_categoryCostsGrid, snapshot.CategoryCosts);
        BindCosts(_projectCostsGrid, snapshot.ProjectCosts);
        BindCosts(_costCenterCostsGrid, snapshot.CostCenterCosts);
    }

    private static void BindCosts(DataGridView grid, IReadOnlyList<CostBreakdownRow> items)
    {
        grid.DataSource = items
            .Select(item => new CostRow(
                item.DimensionKey,
                item.DisplayName,
                item.Amount,
                item.CurrencyCode,
                item.SourceCount))
            .ToArray();
    }

    private void SetBusy(bool busy)
    {
        UseWaitCursor = busy;
        _monthPicker.Enabled = !busy;
        _previousMonthButton.Enabled = !busy;
        _nextMonthButton.Enabled = !busy;
        _currentMonthButton.Enabled = !busy;
        _refreshButton.Enabled = !busy;
    }

    private void ConfigureColumns()
    {
        ConfigureControlChecksGrid();
        ConfigureCurrencySummaryGrid();
        ConfigureOpenInvoicesGrid();
        ConfigureUnresolvedGrid();
        ConfigureFixedCostsGrid();
        ConfigureDeadlinesGrid();
        ConfigureCostGrid(_supplierCostsGrid, "Lieferanten-Nr.");
        ConfigureCostGrid(_categoryCostsGrid, "Kategorie-ID");
        ConfigureCostGrid(_projectCostsGrid, "Projekt-Nr.");
        ConfigureCostGrid(_costCenterCostsGrid, "Kostenstelle");
    }

    private void ConfigureControlChecksGrid()
    {
        AddTextColumn(_controlChecksGrid, "Status", nameof(ControlCheckRow.Status), 100);
        AddTextColumn(_controlChecksGrid, "Prüfung", nameof(ControlCheckRow.Name), 220);
        AddTextColumn(_controlChecksGrid, "Ergebnis", nameof(ControlCheckRow.Details), 500, fill: true);
    }

    private void ConfigureCurrencySummaryGrid()
    {
        AddTextColumn(_controlCurrencyGrid, "Währung", nameof(CurrencySummaryRow.Currency), 70);
        AddMoneyColumn(_controlCurrencyGrid, "Eingänge", nameof(CurrencySummaryRow.Inflow));
        AddMoneyColumn(_controlCurrencyGrid, "Ausgänge", nameof(CurrencySummaryRow.Outflow));
        AddMoneyColumn(_controlCurrencyGrid, "Netto-Cashflow", nameof(CurrencySummaryRow.NetCashFlow));
        AddTextColumn(_controlCurrencyGrid, "Offene Rechn.", nameof(CurrencySummaryRow.OpenInvoiceCount), 85);
        AddTextColumn(_controlCurrencyGrid, "Überfällig", nameof(CurrencySummaryRow.OverdueInvoiceCount), 70);
        AddMoneyColumn(_controlCurrencyGrid, "Offener Betrag", nameof(CurrencySummaryRow.OutstandingInvoiceAmount));
        AddTextColumn(_controlCurrencyGrid, "Ungeklärt", nameof(CurrencySummaryRow.UnresolvedTransactionCount), 70);
        AddMoneyColumn(_controlCurrencyGrid, "Ungeklärt Betrag", nameof(CurrencySummaryRow.UnresolvedTransactionAmount));
        AddTextColumn(_controlCurrencyGrid, "Nicht allok. Pos.", nameof(CurrencySummaryRow.UnallocatedInvoiceLineCount), 90);
        AddMoneyColumn(_controlCurrencyGrid, "Nicht allok. netto", nameof(CurrencySummaryRow.UnallocatedNetAmount));
        AddMoneyColumn(_controlCurrencyGrid, "Fixkosten/Monat", nameof(CurrencySummaryRow.MonthlyFixedCostEquivalent));
    }

    private void ConfigureOpenInvoicesGrid()
    {
        AddTextColumn(_openInvoicesGrid, "SASD-Nr.", nameof(OpenInvoiceRow.InvoiceNumber), 100);
        AddTextColumn(_openInvoicesGrid, "Lieferant", nameof(OpenInvoiceRow.Supplier), 190);
        AddTextColumn(_openInvoicesGrid, "Lieferanten-Nr.", nameof(OpenInvoiceRow.ExternalNumber), 120);
        AddDateColumn(_openInvoicesGrid, "Rechnung", nameof(OpenInvoiceRow.InvoiceDate));
        AddDateColumn(_openInvoicesGrid, "Fällig", nameof(OpenInvoiceRow.DueDate));
        AddTextColumn(_openInvoicesGrid, "Status", nameof(OpenInvoiceRow.Status), 85);
        AddTextColumn(_openInvoicesGrid, "Währ.", nameof(OpenInvoiceRow.Currency), 60);
        AddMoneyColumn(_openInvoicesGrid, "Brutto", nameof(OpenInvoiceRow.Gross));
        AddMoneyColumn(_openInvoicesGrid, "Bezahlt", nameof(OpenInvoiceRow.Paid));
        AddMoneyColumn(_openInvoicesGrid, "Offen", nameof(OpenInvoiceRow.Outstanding));
        AddTextColumn(_openInvoicesGrid, "Überfällig", nameof(OpenInvoiceRow.Overdue), 70, fill: true);
    }

    private void ConfigureUnresolvedGrid()
    {
        AddDateColumn(_unresolvedGrid, "Buchung", nameof(UnresolvedRow.BookingDate));
        AddTextColumn(_unresolvedGrid, "Konto", nameof(UnresolvedRow.BankAccount), 150);
        AddTextColumn(_unresolvedGrid, "Gegenpartei", nameof(UnresolvedRow.Counterparty), 180);
        AddTextColumn(_unresolvedGrid, "Verwendungszweck", nameof(UnresolvedRow.Description), 300, fill: true);
        AddTextColumn(_unresolvedGrid, "Richtung", nameof(UnresolvedRow.Direction), 75);
        AddMoneyColumn(_unresolvedGrid, "Betrag", nameof(UnresolvedRow.Amount));
        AddTextColumn(_unresolvedGrid, "Währ.", nameof(UnresolvedRow.Currency), 60);
    }

    private void ConfigureFixedCostsGrid()
    {
        AddTextColumn(_fixedCostsGrid, "Vertrag", nameof(FixedCostRow.ContractNumber), 100);
        AddTextColumn(_fixedCostsGrid, "Lieferant", nameof(FixedCostRow.Supplier), 180);
        AddTextColumn(_fixedCostsGrid, "Titel", nameof(FixedCostRow.Title), 190, fill: true);
        AddTextColumn(_fixedCostsGrid, "Frequenz", nameof(FixedCostRow.Frequency), 95);
        AddMoneyColumn(_fixedCostsGrid, "Zahlbetrag", nameof(FixedCostRow.ExpectedPayment));
        AddMoneyColumn(_fixedCostsGrid, "Monat äquiv.", nameof(FixedCostRow.MonthlyEquivalent));
        AddMoneyColumn(_fixedCostsGrid, "Jahr äquiv.", nameof(FixedCostRow.AnnualEquivalent));
        AddTextColumn(_fixedCostsGrid, "Währ.", nameof(FixedCostRow.Currency), 60);
    }

    private void ConfigureDeadlinesGrid()
    {
        AddDateColumn(_deadlinesGrid, "Frist", nameof(DeadlineRow.Deadline));
        AddTextColumn(_deadlinesGrid, "Vertrag", nameof(DeadlineRow.ContractNumber), 100);
        AddTextColumn(_deadlinesGrid, "Lieferant", nameof(DeadlineRow.Supplier), 190);
        AddTextColumn(_deadlinesGrid, "Titel", nameof(DeadlineRow.Title), 250, fill: true);
        AddTextColumn(_deadlinesGrid, "Status", nameof(DeadlineRow.Status), 100);
    }

    private static void ConfigureCostGrid(DataGridView grid, string keyHeader)
    {
        AddTextColumn(grid, keyHeader, nameof(CostRow.Key), 115);
        AddTextColumn(grid, "Bezeichnung", nameof(CostRow.Name), 260, fill: true);
        AddMoneyColumn(grid, "Betrag", nameof(CostRow.Amount));
        AddTextColumn(grid, "Währ.", nameof(CostRow.Currency), 60);
        AddTextColumn(grid, "Quellen", nameof(CostRow.SourceCount), 70);
    }

    private static DataGridView CreateReadOnlyGrid()
        => new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToOrderColumns = true,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoGenerateColumns = false,
            RowHeadersVisible = false,
            AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells,
        };

    private static void AddTextColumn(
        DataGridView grid,
        string header,
        string property,
        int width,
        bool fill = false)
        => grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = header,
            DataPropertyName = property,
            Width = width,
            AutoSizeMode = fill ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None,
            MinimumWidth = Math.Min(width, 80),
        });

    private static void AddMoneyColumn(DataGridView grid, string header, string property)
        => grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = header,
            DataPropertyName = property,
            Width = 105,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Alignment = DataGridViewContentAlignment.MiddleRight,
                Format = "N2",
            },
        });

    private static void AddDateColumn(DataGridView grid, string header, string property)
        => grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = header,
            DataPropertyName = property,
            Width = 90,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "dd.MM.yyyy" },
        });

    private static string StatusText(MonthlyControlCheckStatus status)
        => status switch
        {
            MonthlyControlCheckStatus.Ok => "OK",
            MonthlyControlCheckStatus.Attention => "Prüfen",
            MonthlyControlCheckStatus.Information => "Info",
            _ => status.ToString(),
        };

    private static string InvoiceStatusText(InvoiceStatus status)
        => status switch
        {
            InvoiceStatus.Draft => "Entwurf",
            InvoiceStatus.Open => "Offen",
            InvoiceStatus.Disputed => "Klärung",
            InvoiceStatus.Cancelled => "Storniert",
            _ => status.ToString(),
        };

    private static string ContractStatusText(ContractStatus status)
        => status switch
        {
            ContractStatus.Draft => "Entwurf",
            ContractStatus.Active => "Aktiv",
            ContractStatus.NoticeGiven => "Gekündigt",
            ContractStatus.Ended => "Beendet",
            _ => status.ToString(),
        };

    private static string FrequencyText(ContractPaymentFrequency frequency)
        => frequency switch
        {
            ContractPaymentFrequency.Monthly => "Monatlich",
            ContractPaymentFrequency.Quarterly => "Quartal",
            ContractPaymentFrequency.SemiAnnual => "Halbjährlich",
            ContractPaymentFrequency.Annual => "Jährlich",
            ContractPaymentFrequency.OneTime => "Einmalig",
            ContractPaymentFrequency.None => "Keine",
            _ => frequency.ToString(),
        };

    private sealed record ControlCheckRow(string Status, string Name, string Details);

    private sealed record CurrencySummaryRow(
        string Currency,
        decimal Inflow,
        decimal Outflow,
        decimal NetCashFlow,
        int OpenInvoiceCount,
        int OverdueInvoiceCount,
        decimal OutstandingInvoiceAmount,
        int UnresolvedTransactionCount,
        decimal UnresolvedTransactionAmount,
        int UnallocatedInvoiceLineCount,
        decimal UnallocatedNetAmount,
        decimal MonthlyFixedCostEquivalent);

    private sealed record OpenInvoiceRow(
        string InvoiceNumber,
        string Supplier,
        string ExternalNumber,
        DateOnly InvoiceDate,
        DateOnly? DueDate,
        string Status,
        string Currency,
        decimal Gross,
        decimal Paid,
        decimal Outstanding,
        string Overdue);

    private sealed record UnresolvedRow(
        DateOnly BookingDate,
        string BankAccount,
        string Counterparty,
        string Description,
        string Direction,
        decimal Amount,
        string Currency);

    private sealed record FixedCostRow(
        string ContractNumber,
        string Supplier,
        string Title,
        string Frequency,
        decimal ExpectedPayment,
        decimal MonthlyEquivalent,
        decimal AnnualEquivalent,
        string Currency);

    private sealed record DeadlineRow(
        DateOnly Deadline,
        string ContractNumber,
        string Supplier,
        string Title,
        string Status);

    private sealed record CostRow(string Key, string Name, decimal Amount, string Currency, int SourceCount);
}
