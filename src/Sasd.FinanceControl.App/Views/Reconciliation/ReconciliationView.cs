using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.Reconciliation;
using Sasd.FinanceControl.App.Services;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Reconciliation;

/// <summary>
/// Milestone 8 workspace that connects immutable bank movements to invoices and
/// contracts and allocates invoice-line net costs to projects/cost centres.
/// </summary>
public sealed class ReconciliationView : UserControl
{
    private readonly ReconciliationService _service;
    private readonly IUserNotificationService _notifications;
    private readonly ILogger<ReconciliationView> _logger;
    private readonly CancellationTokenSource _lifetime = new();

    private readonly DataGridView _invoiceGrid = CreateGrid();
    private readonly DataGridView _invoiceAllocationGrid = CreateGrid();
    private readonly DataGridView _contractGrid = CreateGrid();
    private readonly DataGridView _contractMatchGrid = CreateGrid();
    private readonly DataGridView _costInvoiceGrid = CreateGrid();
    private readonly DataGridView _lineGrid = CreateGrid();
    private readonly DataGridView _lineAllocationGrid = CreateGrid();
    private readonly DataGridView _projectGrid = CreateGrid();
    private readonly DataGridView _costCenterGrid = CreateGrid();

    /// <summary>Initializes the Milestone 8 reconciliation workspace.</summary>
    public ReconciliationView(
        ReconciliationService service,
        IUserNotificationService notifications,
        ILogger<ReconciliationView> logger)
    {
        _service = service;
        _notifications = notifications;
        _logger = logger;
        Dock = DockStyle.Fill;
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildUi();
        _ = ReloadAllAsync();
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
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(1200, 0),
            Text =
                "Milestone 8: Bankbewegungen bleiben unveränderlich. Zahlungszuordnungen und Kostenallokationen " +
                "werden als eigene, stornierbare Historie gespeichert. Projekte und Kostenstellen bleiben getrennte Dimensionen.",
            Margin = new Padding(0, 0, 0, 8),
        }, 0, 0);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(CreateInvoicePaymentsTab());
        tabs.TabPages.Add(CreateContractPaymentsTab());
        tabs.TabPages.Add(CreateCostAllocationTab());
        tabs.TabPages.Add(CreateCostObjectsTab());
        root.Controls.Add(tabs, 0, 1);
        Controls.Add(root);
    }

    private TabPage CreateInvoicePaymentsTab()
    {
        ConfigureInvoiceGrid();
        ConfigureInvoiceAllocationGrid();
        _invoiceGrid.SelectionChanged += async (_, _) => await LoadSelectedInvoiceAllocationsAsync();

        var page = new TabPage("Rechnungszahlungen");
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        var refresh = new Button { Text = "Aktualisieren", AutoSize = true };
        refresh.Click += async (_, _) => await LoadInvoicesAsync();
        var allocate = new Button { Text = "Zahlung zuordnen …", AutoSize = true };
        allocate.Click += async (_, _) => await AllocateInvoicePaymentAsync();
        var voidButton = new Button { Text = "Zuordnung stornieren …", AutoSize = true };
        voidButton.Click += async (_, _) => await VoidInvoicePaymentAsync();
        toolbar.Controls.AddRange([refresh, allocate, voidButton]);
        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(_invoiceGrid, 0, 1);
        root.Controls.Add(_invoiceAllocationGrid, 0, 2);
        page.Controls.Add(root);
        return page;
    }

    private TabPage CreateContractPaymentsTab()
    {
        ConfigureContractGrid();
        ConfigureContractMatchGrid();
        _contractGrid.SelectionChanged += async (_, _) => await LoadSelectedContractMatchesAsync();

        var page = new TabPage("Vertragszahlungen");
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        var refresh = new Button { Text = "Aktualisieren", AutoSize = true };
        refresh.Click += async (_, _) => await LoadContractsAsync();
        var match = new Button { Text = "Bankzahlung verknüpfen …", AutoSize = true };
        match.Click += async (_, _) => await MatchContractPaymentAsync();
        var voidButton = new Button { Text = "Verknüpfung stornieren …", AutoSize = true };
        voidButton.Click += async (_, _) => await VoidContractMatchAsync();
        toolbar.Controls.AddRange([refresh, match, voidButton]);
        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(_contractGrid, 0, 1);
        root.Controls.Add(_contractMatchGrid, 0, 2);
        page.Controls.Add(root);
        return page;
    }

    private TabPage CreateCostAllocationTab()
    {
        ConfigureCostInvoiceGrid();
        ConfigureLineGrid();
        ConfigureLineAllocationGrid();
        _costInvoiceGrid.SelectionChanged += async (_, _) => await LoadSelectedInvoiceLinesAsync();
        _lineGrid.SelectionChanged += (_, _) => ShowSelectedLineAllocations();

        var page = new TabPage("Kostenallokation");
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 30F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 35F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 35F));
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        var refresh = new Button { Text = "Aktualisieren", AutoSize = true };
        refresh.Click += async (_, _) => await LoadCostInvoicesAsync();
        var allocate = new Button { Text = "Position zuordnen …", AutoSize = true };
        allocate.Click += async (_, _) => await AllocateCostAsync();
        var voidButton = new Button { Text = "Allokation stornieren …", AutoSize = true };
        voidButton.Click += async (_, _) => await VoidCostAllocationAsync();
        toolbar.Controls.AddRange([refresh, allocate, voidButton]);
        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(_costInvoiceGrid, 0, 1);
        root.Controls.Add(_lineGrid, 0, 2);
        root.Controls.Add(_lineAllocationGrid, 0, 3);
        page.Controls.Add(root);
        return page;
    }

    private TabPage CreateCostObjectsTab()
    {
        ConfigureProjectGrid();
        ConfigureCostCenterGrid();

        var page = new TabPage("Projekte & Kostenstellen");
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            Size = new Size(1000, 650),
        };
        // Set minimum sizes and distance only after an initial size exists.
        // This avoids the WinForms SplitterDistance startup exception fixed in M6.
        split.Panel1MinSize = 180;
        split.Panel2MinSize = 180;
        split.SplitterDistance = 300;
        split.Panel1.Controls.Add(CreateProjectPanel());
        split.Panel2.Controls.Add(CreateCostCenterPanel());
        page.Controls.Add(split);
        return page;
    }

    private Control CreateProjectPanel()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(8) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        var create = new Button { Text = "Projekt neu …", AutoSize = true };
        create.Click += async (_, _) => await CreateProjectAsync();
        var edit = new Button { Text = "Projekt bearbeiten …", AutoSize = true };
        edit.Click += async (_, _) => await EditProjectAsync();
        var toggle = new Button { Text = "Aktiv/Inaktiv", AutoSize = true };
        toggle.Click += async (_, _) => await ToggleProjectAsync();
        toolbar.Controls.Add(new Label { Text = "Projekte", Font = new Font(Font, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 7, 12, 0) });
        toolbar.Controls.AddRange([create, edit, toggle]);
        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(_projectGrid, 0, 1);
        return root;
    }

    private Control CreateCostCenterPanel()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(8) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        var create = new Button { Text = "Kostenstelle neu …", AutoSize = true };
        create.Click += async (_, _) => await CreateCostCenterAsync();
        var edit = new Button { Text = "Kostenstelle bearbeiten …", AutoSize = true };
        edit.Click += async (_, _) => await EditCostCenterAsync();
        var toggle = new Button { Text = "Aktiv/Inaktiv", AutoSize = true };
        toggle.Click += async (_, _) => await ToggleCostCenterAsync();
        toolbar.Controls.Add(new Label { Text = "Kostenstellen", Font = new Font(Font, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 7, 12, 0) });
        toolbar.Controls.AddRange([create, edit, toggle]);
        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(_costCenterGrid, 0, 1);
        return root;
    }

    private async Task ReloadAllAsync()
    {
        await LoadInvoicesAsync();
        await LoadContractsAsync();
        await LoadCostInvoicesAsync();
        await LoadProjectsAsync();
        await LoadCostCentersAsync();
    }

    private async Task LoadInvoicesAsync(Guid? selectId = null)
    {
        await RunAsync("Rechnungsabgleich konnte nicht geladen werden.", async () =>
        {
            var items = await _service.SearchInvoicePaymentSummariesAsync(null, _lifetime.Token);
            _invoiceGrid.DataSource = items.Select(ToInvoiceRow).ToList();
            SelectRow(_invoiceGrid, selectId, row => ((InvoiceRow)row).Id);
            await LoadSelectedInvoiceAllocationsAsync();
        });
    }

    private async Task LoadSelectedInvoiceAllocationsAsync()
    {
        if (_invoiceGrid.CurrentRow?.DataBoundItem is not InvoiceRow row)
        {
            _invoiceAllocationGrid.DataSource = null;
            return;
        }
        try
        {
            var summary = await _service.GetInvoicePaymentSummaryAsync(row.Id, _lifetime.Token);
            _invoiceAllocationGrid.DataSource = summary.Allocations.Select(item => new InvoiceAllocationRow(
                item.Id,
                item.BookingDate.ToString("dd.MM.yyyy"),
                item.Counterparty,
                item.Description,
                $"{item.AllocatedAmount:N2} {item.CurrencyCode}",
                item.IsVoided ? "Storniert" : "Aktiv",
                item.Note ?? string.Empty)).ToList();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception exception) { ReportError("Zahlungszuordnungen konnten nicht geladen werden.", exception); }
    }

    private async Task AllocateInvoicePaymentAsync()
    {
        if (_invoiceGrid.CurrentRow?.DataBoundItem is not InvoiceRow row) { ShowSelect("Bitte zuerst eine Rechnung auswählen."); return; }
        await RunAsync("Die Zahlung konnte nicht zugeordnet werden.", async () =>
        {
            var summary = await _service.GetInvoicePaymentSummaryAsync(row.Id, _lifetime.Token);
            if (summary.OutstandingAmount <= 0m) { _notifications.ShowInformation("Zahlungsabgleich", "Die Rechnung ist bereits vollständig bezahlt."); return; }
            var candidates = await _service.SearchInvoicePaymentCandidatesAsync(row.Id, null, _lifetime.Token);
            if (candidates.Count == 0) { _notifications.ShowInformation("Zahlungsabgleich", "Es gibt keine passende unverbrauchte Soll-Buchung in derselben Währung."); return; }
            using var dialog = new BankTransactionSelectionDialog(candidates, summary.OutstandingAmount, "Rechnungszahlung zuordnen");
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.SelectedCandidate is null) return;
            await _service.AllocateInvoicePaymentAsync(new AllocateInvoicePaymentRequest(row.Id, dialog.SelectedCandidate.BankTransactionId, dialog.Amount, dialog.Note), _lifetime.Token);
            await LoadInvoicesAsync(row.Id);
        });
    }

    private async Task VoidInvoicePaymentAsync()
    {
        if (_invoiceGrid.CurrentRow?.DataBoundItem is not InvoiceRow invoice || _invoiceAllocationGrid.CurrentRow?.DataBoundItem is not InvoiceAllocationRow allocation) { ShowSelect("Bitte Rechnung und aktive Zuordnung auswählen."); return; }
        if (allocation.State != "Aktiv") { _notifications.ShowInformation("Zahlungsabgleich", "Diese Zuordnung ist bereits storniert."); return; }
        using var dialog = new VoidReasonDialog("Zahlungszuordnung stornieren");
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        await RunAsync("Die Zahlungszuordnung konnte nicht storniert werden.", async () =>
        {
            await _service.VoidInvoicePaymentAllocationAsync(invoice.Id, new VoidAllocationRequest(allocation.Id, dialog.Reason), _lifetime.Token);
            await LoadInvoicesAsync(invoice.Id);
        });
    }

    private async Task LoadContractsAsync(Guid? selectId = null)
    {
        await RunAsync("Vertragszahlungen konnten nicht geladen werden.", async () =>
        {
            var items = await _service.SearchContractPaymentSummariesAsync(null, _lifetime.Token);
            _contractGrid.DataSource = items.Select(item => new ContractRow(
                item.ContractId,
                item.ContractNumber,
                item.SupplierDisplayName,
                item.Title,
                item.ExpectedAmount is decimal amount ? $"{amount:N2} {item.CurrencyCode}" : string.Empty,
                item.Matches.Count(match => !match.IsVoided))).ToList();
            SelectRow(_contractGrid, selectId, row => ((ContractRow)row).Id);
            await LoadSelectedContractMatchesAsync();
        });
    }

    private async Task LoadSelectedContractMatchesAsync()
    {
        if (_contractGrid.CurrentRow?.DataBoundItem is not ContractRow row) { _contractMatchGrid.DataSource = null; return; }
        try
        {
            var summary = await _service.GetContractPaymentSummaryAsync(row.Id, _lifetime.Token);
            _contractMatchGrid.DataSource = summary.Matches.Select(item => new ContractMatchRow(
                item.Id,
                item.BookingDate.ToString("dd.MM.yyyy"),
                item.Counterparty,
                item.Description,
                $"{item.Amount:N2} {item.CurrencyCode}",
                item.IsVoided ? "Storniert" : "Aktiv",
                item.Note ?? string.Empty)).ToList();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception exception) { ReportError("Vertrags-Zahlungsverknüpfungen konnten nicht geladen werden.", exception); }
    }

    private async Task MatchContractPaymentAsync()
    {
        if (_contractGrid.CurrentRow?.DataBoundItem is not ContractRow row) { ShowSelect("Bitte zuerst einen Vertrag auswählen."); return; }
        await RunAsync("Die Bankzahlung konnte nicht mit dem Vertrag verknüpft werden.", async () =>
        {
            var candidates = await _service.SearchContractPaymentCandidatesAsync(row.Id, null, _lifetime.Token);
            if (candidates.Count == 0) { _notifications.ShowInformation("Zahlungsabgleich", "Es gibt keine passende Soll-Buchung in derselben Währung."); return; }
            using var dialog = new BankTransactionSelectionDialog(candidates, null, "Vertragszahlung verknüpfen");
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.SelectedCandidate is null) return;
            await _service.MatchContractPaymentAsync(new MatchContractPaymentRequest(row.Id, dialog.SelectedCandidate.BankTransactionId, dialog.Note), _lifetime.Token);
            await LoadContractsAsync(row.Id);
        });
    }

    private async Task VoidContractMatchAsync()
    {
        if (_contractGrid.CurrentRow?.DataBoundItem is not ContractRow contract || _contractMatchGrid.CurrentRow?.DataBoundItem is not ContractMatchRow match) { ShowSelect("Bitte Vertrag und aktive Verknüpfung auswählen."); return; }
        if (match.State != "Aktiv") { _notifications.ShowInformation("Zahlungsabgleich", "Diese Verknüpfung ist bereits storniert."); return; }
        using var dialog = new VoidReasonDialog("Vertrags-Zahlungsverknüpfung stornieren");
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        await RunAsync("Die Verknüpfung konnte nicht storniert werden.", async () =>
        {
            await _service.VoidContractPaymentMatchAsync(contract.Id, new VoidAllocationRequest(match.Id, dialog.Reason), _lifetime.Token);
            await LoadContractsAsync(contract.Id);
        });
    }

    private async Task LoadCostInvoicesAsync(Guid? selectId = null)
    {
        await RunAsync("Rechnungen für die Kostenallokation konnten nicht geladen werden.", async () =>
        {
            var items = await _service.SearchInvoicePaymentSummariesAsync(null, _lifetime.Token);
            _costInvoiceGrid.DataSource = items.Where(item => item.InvoiceStatus != InvoiceStatus.Cancelled).Select(ToInvoiceRow).ToList();
            SelectRow(_costInvoiceGrid, selectId, row => ((InvoiceRow)row).Id);
            await LoadSelectedInvoiceLinesAsync();
        });
    }

    private async Task LoadSelectedInvoiceLinesAsync()
    {
        if (_costInvoiceGrid.CurrentRow?.DataBoundItem is not InvoiceRow row) { _lineGrid.DataSource = null; _lineAllocationGrid.DataSource = null; return; }
        try
        {
            var lines = await _service.GetInvoiceLineCostSummariesAsync(row.Id, _lifetime.Token);
            _lineGrid.DataSource = lines.Select(item => new LineRow(
                item,
                item.Position,
                item.Description,
                $"{item.LineNetAmount:N2} {item.CurrencyCode}",
                $"{item.AllocatedNetAmount:N2} {item.CurrencyCode}",
                $"{item.RemainingNetAmount:N2} {item.CurrencyCode}")).ToList();
            ShowSelectedLineAllocations();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception exception) { ReportError("Rechnungspositionen konnten nicht geladen werden.", exception); }
    }

    private void ShowSelectedLineAllocations()
    {
        if (_lineGrid.CurrentRow?.DataBoundItem is not LineRow row) { _lineAllocationGrid.DataSource = null; return; }
        _lineAllocationGrid.DataSource = row.Summary.Allocations.Select(item => new CostAllocationRow(
            item.Id,
            item.ProjectDisplayName ?? string.Empty,
            item.CostCenterDisplayName ?? string.Empty,
            $"{item.NetAmount:N2}",
            item.IsVoided ? "Storniert" : "Aktiv",
            item.Note ?? string.Empty)).ToList();
    }

    private async Task AllocateCostAsync()
    {
        if (_costInvoiceGrid.CurrentRow?.DataBoundItem is not InvoiceRow invoice || _lineGrid.CurrentRow?.DataBoundItem is not LineRow line) { ShowSelect("Bitte eine Rechnung und Rechnungsposition auswählen."); return; }
        if (line.Summary.RemainingNetAmount == 0m) { _notifications.ShowInformation("Kostenallokation", "Die Position ist bereits vollständig zugeordnet."); return; }
        await RunAsync("Die Kostenallokation konnte nicht gespeichert werden.", async () =>
        {
            var projects = await _service.SearchProjectsAsync(null, false, _lifetime.Token);
            var costCenters = await _service.SearchCostCentersAsync(null, false, _lifetime.Token);
            if (projects.Count == 0 && costCenters.Count == 0) { _notifications.ShowInformation("Kostenallokation", "Bitte zuerst mindestens ein Projekt oder eine Kostenstelle anlegen."); return; }
            using var dialog = new CostAllocationDialog(projects, costCenters, line.Summary.RemainingNetAmount, line.Summary.CurrencyCode);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
            await _service.AllocateInvoiceLineCostAsync(new AllocateInvoiceLineCostRequest(invoice.Id, line.Summary.InvoiceLineId, dialog.ProjectId, dialog.CostCenterId, dialog.NetAmount, dialog.Note), _lifetime.Token);
            await LoadSelectedInvoiceLinesAsync();
        });
    }

    private async Task VoidCostAllocationAsync()
    {
        if (_costInvoiceGrid.CurrentRow?.DataBoundItem is not InvoiceRow invoice || _lineAllocationGrid.CurrentRow?.DataBoundItem is not CostAllocationRow allocation) { ShowSelect("Bitte eine Rechnung, Position und aktive Allokation auswählen."); return; }
        if (allocation.State != "Aktiv") { _notifications.ShowInformation("Kostenallokation", "Diese Allokation ist bereits storniert."); return; }
        using var dialog = new VoidReasonDialog("Kostenallokation stornieren");
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        await RunAsync("Die Kostenallokation konnte nicht storniert werden.", async () =>
        {
            await _service.VoidInvoiceLineCostAllocationAsync(invoice.Id, new VoidAllocationRequest(allocation.Id, dialog.Reason), _lifetime.Token);
            await LoadSelectedInvoiceLinesAsync();
        });
    }

    private async Task LoadProjectsAsync(Guid? selectId = null)
    {
        await RunAsync("Projekte konnten nicht geladen werden.", async () =>
        {
            var items = await _service.SearchProjectsAsync(null, true, _lifetime.Token);
            _projectGrid.DataSource = items.Select(item => new ProjectRow(item, item.ProjectNumber, item.Name, item.StartDate?.ToString("dd.MM.yyyy") ?? string.Empty, item.EndDate?.ToString("dd.MM.yyyy") ?? string.Empty, item.IsActive ? "Aktiv" : "Inaktiv")).ToList();
            SelectRow(_projectGrid, selectId, row => ((ProjectRow)row).Item.Id);
        });
    }

    private async Task CreateProjectAsync()
    {
        using var dialog = new ProjectEditDialog();
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        await RunAsync("Das Projekt konnte nicht angelegt werden.", async () =>
        {
            var item = await _service.CreateProjectAsync(new CreateProjectRequest(dialog.ProjectName, dialog.Description, dialog.StartDate, dialog.EndDate), _lifetime.Token);
            await LoadProjectsAsync(item.Id);
        });
    }

    private async Task EditProjectAsync()
    {
        if (_projectGrid.CurrentRow?.DataBoundItem is not ProjectRow row) { ShowSelect("Bitte zuerst ein Projekt auswählen."); return; }
        using var dialog = new ProjectEditDialog(row.Item);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        await RunAsync("Das Projekt konnte nicht bearbeitet werden.", async () =>
        {
            await _service.UpdateProjectAsync(new UpdateProjectRequest(row.Item.Id, dialog.ProjectName, dialog.Description, dialog.StartDate, dialog.EndDate), _lifetime.Token);
            await LoadProjectsAsync(row.Item.Id);
        });
    }

    private async Task ToggleProjectAsync()
    {
        if (_projectGrid.CurrentRow?.DataBoundItem is not ProjectRow row) { ShowSelect("Bitte zuerst ein Projekt auswählen."); return; }
        await RunAsync("Der Projektstatus konnte nicht geändert werden.", async () =>
        {
            await _service.SetProjectActiveAsync(row.Item.Id, !row.Item.IsActive, _lifetime.Token);
            await LoadProjectsAsync(row.Item.Id);
        });
    }

    private async Task LoadCostCentersAsync(Guid? selectId = null)
    {
        await RunAsync("Kostenstellen konnten nicht geladen werden.", async () =>
        {
            var items = await _service.SearchCostCentersAsync(null, true, _lifetime.Token);
            _costCenterGrid.DataSource = items.Select(item => new CostCenterRow(item, item.Code, item.Name, item.IsActive ? "Aktiv" : "Inaktiv")).ToList();
            SelectRow(_costCenterGrid, selectId, row => ((CostCenterRow)row).Item.Id);
        });
    }

    private async Task CreateCostCenterAsync()
    {
        using var dialog = new CostCenterEditDialog();
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        await RunAsync("Die Kostenstelle konnte nicht angelegt werden.", async () =>
        {
            var item = await _service.CreateCostCenterAsync(new CreateCostCenterRequest(dialog.Code, dialog.CostCenterName, dialog.Description), _lifetime.Token);
            await LoadCostCentersAsync(item.Id);
        });
    }

    private async Task EditCostCenterAsync()
    {
        if (_costCenterGrid.CurrentRow?.DataBoundItem is not CostCenterRow row) { ShowSelect("Bitte zuerst eine Kostenstelle auswählen."); return; }
        using var dialog = new CostCenterEditDialog(row.Item);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        await RunAsync("Die Kostenstelle konnte nicht bearbeitet werden.", async () =>
        {
            await _service.UpdateCostCenterAsync(new UpdateCostCenterRequest(row.Item.Id, dialog.CostCenterName, dialog.Description), _lifetime.Token);
            await LoadCostCentersAsync(row.Item.Id);
        });
    }

    private async Task ToggleCostCenterAsync()
    {
        if (_costCenterGrid.CurrentRow?.DataBoundItem is not CostCenterRow row) { ShowSelect("Bitte zuerst eine Kostenstelle auswählen."); return; }
        await RunAsync("Der Kostenstellenstatus konnte nicht geändert werden.", async () =>
        {
            await _service.SetCostCenterActiveAsync(row.Item.Id, !row.Item.IsActive, _lifetime.Token);
            await LoadCostCentersAsync(row.Item.Id);
        });
    }

    private async Task RunAsync(string errorMessage, Func<Task> action)
    {
        try
        {
            UseWaitCursor = true;
            await action();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception exception) { ReportError(errorMessage, exception); }
        finally { UseWaitCursor = false; }
    }

    private void ReportError(string message, Exception exception)
    {
        _logger.LogError(exception, "{Message}", message);
        _notifications.ShowError("Zahlungsabgleich", message + Environment.NewLine + exception.Message);
    }

    private void ShowSelect(string message) => _notifications.ShowInformation("Zahlungsabgleich", message);

    private static InvoiceRow ToInvoiceRow(InvoicePaymentSummary item)
        => new(
            item.InvoiceId,
            item.InvoiceNumber,
            item.SupplierDisplayName,
            item.ExternalInvoiceNumber ?? string.Empty,
            item.InvoiceDate.ToString("dd.MM.yyyy"),
            $"{item.GrossAmount:N2} {item.CurrencyCode}",
            $"{item.PaidAmount:N2} {item.CurrencyCode}",
            $"{item.OutstandingAmount:N2} {item.CurrencyCode}",
            item.CoverageStatus switch
            {
                InvoicePaymentCoverageStatus.Open => "Offen",
                InvoicePaymentCoverageStatus.PartiallyPaid => "Teilbezahlt",
                InvoicePaymentCoverageStatus.Paid => "Bezahlt",
                _ => item.CoverageStatus.ToString(),
            });

    private static void SelectRow(DataGridView grid, Guid? id, Func<object, Guid> getId)
    {
        grid.ClearSelection();
        if (id is null || grid.Rows.Count == 0) return;
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.DataBoundItem is object item && getId(item) == id.Value)
            {
                row.Selected = true;
                if (row.Cells.Count > 0) grid.CurrentCell = row.Cells[0];
                return;
            }
        }
    }

    private static DataGridView CreateGrid()
        => new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoGenerateColumns = false,
            RowHeadersVisible = false,
        };

    private void ConfigureInvoiceGrid()
    {
        _invoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "SASD-Nr.", DataPropertyName = nameof(InvoiceRow.Number), Width = 105 });
        _invoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Lieferant", DataPropertyName = nameof(InvoiceRow.Supplier), Width = 220 });
        _invoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Lieferanten-Nr.", DataPropertyName = nameof(InvoiceRow.ExternalNumber), Width = 130 });
        _invoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Datum", DataPropertyName = nameof(InvoiceRow.Date), Width = 90 });
        _invoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Brutto", DataPropertyName = nameof(InvoiceRow.Gross), Width = 120 });
        _invoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Bezahlt", DataPropertyName = nameof(InvoiceRow.Paid), Width = 120 });
        _invoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Offen", DataPropertyName = nameof(InvoiceRow.Outstanding), Width = 120 });
        _invoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zahlungsstatus", DataPropertyName = nameof(InvoiceRow.PaymentStatus), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 110 });
    }

    private void ConfigureInvoiceAllocationGrid()
    {
        _invoiceAllocationGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Datum", DataPropertyName = nameof(InvoiceAllocationRow.Date), Width = 90 });
        _invoiceAllocationGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zahlungspartner", DataPropertyName = nameof(InvoiceAllocationRow.Counterparty), Width = 180 });
        _invoiceAllocationGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Verwendungszweck", DataPropertyName = nameof(InvoiceAllocationRow.Description), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 240 });
        _invoiceAllocationGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zugeordnet", DataPropertyName = nameof(InvoiceAllocationRow.Amount), Width = 120 });
        _invoiceAllocationGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = nameof(InvoiceAllocationRow.State), Width = 90 });
        _invoiceAllocationGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Notiz", DataPropertyName = nameof(InvoiceAllocationRow.Note), Width = 180 });
    }

    private void ConfigureContractGrid()
    {
        _contractGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "SASD-Nr.", DataPropertyName = nameof(ContractRow.Number), Width = 105 });
        _contractGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Lieferant", DataPropertyName = nameof(ContractRow.Supplier), Width = 220 });
        _contractGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Vertrag", DataPropertyName = nameof(ContractRow.Title), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 220 });
        _contractGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Erwartet", DataPropertyName = nameof(ContractRow.Expected), Width = 120 });
        _contractGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zahlungen", DataPropertyName = nameof(ContractRow.ActiveMatches), Width = 80 });
    }

    private void ConfigureContractMatchGrid()
    {
        _contractMatchGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Datum", DataPropertyName = nameof(ContractMatchRow.Date), Width = 90 });
        _contractMatchGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zahlungspartner", DataPropertyName = nameof(ContractMatchRow.Counterparty), Width = 180 });
        _contractMatchGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Verwendungszweck", DataPropertyName = nameof(ContractMatchRow.Description), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 240 });
        _contractMatchGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Betrag", DataPropertyName = nameof(ContractMatchRow.Amount), Width = 120 });
        _contractMatchGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = nameof(ContractMatchRow.State), Width = 90 });
        _contractMatchGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Notiz", DataPropertyName = nameof(ContractMatchRow.Note), Width = 180 });
    }

    private void ConfigureCostInvoiceGrid()
    {
        _costInvoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "SASD-Nr.", DataPropertyName = nameof(InvoiceRow.Number), Width = 105 });
        _costInvoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Lieferant", DataPropertyName = nameof(InvoiceRow.Supplier), Width = 220 });
        _costInvoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Datum", DataPropertyName = nameof(InvoiceRow.Date), Width = 90 });
        _costInvoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Brutto", DataPropertyName = nameof(InvoiceRow.Gross), Width = 120 });
        _costInvoiceGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = nameof(InvoiceRow.PaymentStatus), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
    }

    private void ConfigureLineGrid()
    {
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pos.", DataPropertyName = nameof(LineRow.Position), Width = 55 });
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Beschreibung", DataPropertyName = nameof(LineRow.Description), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 260 });
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Netto", DataPropertyName = nameof(LineRow.Net), Width = 120 });
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zugeordnet", DataPropertyName = nameof(LineRow.Allocated), Width = 120 });
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Offen", DataPropertyName = nameof(LineRow.Remaining), Width = 120 });
    }

    private void ConfigureLineAllocationGrid()
    {
        _lineAllocationGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Projekt", DataPropertyName = nameof(CostAllocationRow.Project), Width = 220 });
        _lineAllocationGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kostenstelle", DataPropertyName = nameof(CostAllocationRow.CostCenter), Width = 220 });
        _lineAllocationGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Netto", DataPropertyName = nameof(CostAllocationRow.Amount), Width = 110 });
        _lineAllocationGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = nameof(CostAllocationRow.State), Width = 90 });
        _lineAllocationGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Notiz", DataPropertyName = nameof(CostAllocationRow.Note), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 180 });
    }

    private void ConfigureProjectGrid()
    {
        _projectGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Projekt-Nr.", DataPropertyName = nameof(ProjectRow.Number), Width = 110 });
        _projectGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", DataPropertyName = nameof(ProjectRow.Name), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 220 });
        _projectGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Start", DataPropertyName = nameof(ProjectRow.Start), Width = 90 });
        _projectGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ende", DataPropertyName = nameof(ProjectRow.End), Width = 90 });
        _projectGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = nameof(ProjectRow.State), Width = 80 });
    }

    private void ConfigureCostCenterGrid()
    {
        _costCenterGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kennung", DataPropertyName = nameof(CostCenterRow.Code), Width = 120 });
        _costCenterGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", DataPropertyName = nameof(CostCenterRow.Name), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 260 });
        _costCenterGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = nameof(CostCenterRow.State), Width = 80 });
    }

    private sealed record InvoiceRow(Guid Id, string Number, string Supplier, string ExternalNumber, string Date, string Gross, string Paid, string Outstanding, string PaymentStatus);
    private sealed record InvoiceAllocationRow(Guid Id, string Date, string Counterparty, string Description, string Amount, string State, string Note);
    private sealed record ContractRow(Guid Id, string Number, string Supplier, string Title, string Expected, int ActiveMatches);
    private sealed record ContractMatchRow(Guid Id, string Date, string Counterparty, string Description, string Amount, string State, string Note);
    private sealed record LineRow(InvoiceLineCostSummary Summary, int Position, string Description, string Net, string Allocated, string Remaining);
    private sealed record CostAllocationRow(Guid Id, string Project, string CostCenter, string Amount, string State, string Note);
    private sealed record ProjectRow(ProjectListItem Item, string Number, string Name, string Start, string End, string State);
    private sealed record CostCenterRow(CostCenterListItem Item, string Code, string Name, string State);
}
