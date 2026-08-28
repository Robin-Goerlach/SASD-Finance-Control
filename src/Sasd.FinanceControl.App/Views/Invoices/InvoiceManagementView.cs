using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Invoices;
using Sasd.FinanceControl.Application.Reconciliation;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.App.Services;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Invoices;

/// <summary>
/// Workspace for incoming supplier invoices, including Milestone 13 CSV line import.
/// </summary>
public sealed class InvoiceManagementView : UserControl
{
    private readonly InvoiceService _invoiceService;
    private readonly IInvoiceLineFileImporter _invoiceLineImporter;
    private readonly ReconciliationService _reconciliationService;
    private readonly SupplierService _supplierService;
    private readonly DocumentArchiveService _documentArchive;
    private readonly IUserNotificationService _notifications;
    private readonly ILogger<InvoiceManagementView> _logger;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TextBox _search = new() { Width = 260, PlaceholderText = "Nummer, Position, Notiz …" };
    private readonly ComboBox _status = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 125 };
    private readonly CheckBox _includeCancelled = new() { Text = "Stornierte anzeigen", AutoSize = true };
    private readonly DataGridView _grid = new();

    /// <summary>Initializes the invoice workspace.</summary>
    public InvoiceManagementView(
        InvoiceService invoiceService,
        IInvoiceLineFileImporter invoiceLineImporter,
        ReconciliationService reconciliationService,
        SupplierService supplierService,
        DocumentArchiveService documentArchive,
        IUserNotificationService notifications,
        ILogger<InvoiceManagementView> logger)
    {
        _invoiceService = invoiceService;
        _invoiceLineImporter = invoiceLineImporter;
        _reconciliationService = reconciliationService;
        _supplierService = supplierService;
        _documentArchive = documentArchive;
        _notifications = notifications;
        _logger = logger;
        Dock = DockStyle.Fill;
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildUi();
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
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(1100, 0),
            Text = "Milestone 13: Eingangsrechnungen behalten ihre stabilen Positionen und den aus Banktransaktionen abgeleiteten Zahlungsstatus. Zusätzlich können Rechnungspositionen jetzt kontrolliert per CSV mit Vorschau und Zeilendiagnose übernommen werden; bestätigte CSV-Quellen werden nach dem Speichern im Dokumentenarchiv gesichert.",
            Margin = new Padding(0, 0, 0, 8),
        }, 0, 0);

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(0, 0, 0, 8) };
        toolbar.Controls.Add(_search);
        _status.Items.AddRange([
            new StatusOption(null, "Alle Status"),
            new StatusOption(InvoiceStatus.Draft, "Entwurf"),
            new StatusOption(InvoiceStatus.Open, "Offen"),
            new StatusOption(InvoiceStatus.Disputed, "In Klärung"),
            new StatusOption(InvoiceStatus.Cancelled, "Storniert"),
        ]);
        _status.SelectedIndex = 0;
        toolbar.Controls.Add(_status);
        toolbar.Controls.Add(_includeCancelled);
        var filter = new Button { Text = "Filtern", AutoSize = true };
        filter.Click += async (_, _) => await LoadAsync();
        var create = new Button { Text = "Neu", AutoSize = true };
        create.Click += async (_, _) => await CreateAsync();
        var edit = new Button { Text = "Bearbeiten", AutoSize = true };
        edit.Click += async (_, _) => await EditSelectedAsync();
        var link = new Button { Text = "Dokument verknüpfen …", AutoSize = true };
        link.Click += async (_, _) => await LinkDocumentAsync();
        var refresh = new Button { Text = "Aktualisieren", AutoSize = true };
        refresh.Click += async (_, _) => await LoadAsync();
        toolbar.Controls.AddRange([filter, create, edit, link, refresh]);
        root.Controls.Add(toolbar, 0, 1);

        ConfigureGrid();
        root.Controls.Add(_grid, 0, 2);
        Controls.Add(root);
    }

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoGenerateColumns = false;
        _grid.RowHeadersVisible = false;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "SASD-Nr.", DataPropertyName = nameof(InvoiceRow.InternalNumber), Width = 105 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Lieferant", DataPropertyName = nameof(InvoiceRow.Supplier), Width = 200 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Lieferanten-Nr.", DataPropertyName = nameof(InvoiceRow.ExternalNumber), Width = 135 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Datum", DataPropertyName = nameof(InvoiceRow.InvoiceDate), Width = 90 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fällig", DataPropertyName = nameof(InvoiceRow.DueDate), Width = 90 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = nameof(InvoiceRow.Status), Width = 100 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Brutto", DataPropertyName = nameof(InvoiceRow.Gross), Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pos.", DataPropertyName = nameof(InvoiceRow.LineCount), Width = 55 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zahlung", DataPropertyName = nameof(InvoiceRow.PaymentState), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 160 });
        _grid.CellDoubleClick += async (_, args) => { if (args.RowIndex >= 0) await EditSelectedAsync(); };
    }

    private async Task LoadAsync(Guid? selectId = null)
    {
        try
        {
            SetBusy(true);
            var status = (_status.SelectedItem as StatusOption)?.Status;
            var items = await _invoiceService.SearchAsync(
                new InvoiceSearchCriteria(_search.Text, null, status, _includeCancelled.Checked),
                _lifetime.Token);
            var rows = new List<InvoiceRow>(items.Count);
            foreach (var item in items)
            {
                var payment = await _reconciliationService
                    .GetInvoicePaymentSummaryAsync(item.Id, _lifetime.Token);
                rows.Add(new InvoiceRow(
                    item.Id,
                    item.InvoiceNumber,
                    $"{item.SupplierNumber} – {item.SupplierName}",
                    item.ExternalInvoiceNumber ?? string.Empty,
                    item.InvoiceDate.ToString("dd.MM.yyyy"),
                    item.DueDate?.ToString("dd.MM.yyyy") ?? string.Empty,
                    StatusText(item.Status),
                    $"{item.GrossAmount:N2} {item.CurrencyCode}",
                    item.LineCount,
                    PaymentStatusText(payment)));
            }
            _grid.DataSource = rows;
            _grid.ClearSelection();
            if (selectId is Guid id)
            {
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    if (row.DataBoundItem is InvoiceRow item && item.Id == id)
                    {
                        row.Selected = true;
                        _grid.CurrentCell = row.Cells[0];
                        break;
                    }
                }
            }
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Rechnungen konnten nicht geladen werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task CreateAsync()
    {
        try
        {
            var suppliers = await _supplierService.SearchAsync(null, includeInactive: false, cancellationToken: _lifetime.Token);
            if (suppliers.Count == 0)
            {
                _notifications.ShowError("Rechnungen", "Bitte zuerst mindestens einen aktiven Lieferanten anlegen.");
                return;
            }
            using var dialog = new InvoiceEditDialog(suppliers, _invoiceLineImporter);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.CreateRequest is null)
            {
                return;
            }

            SetBusy(true);
            var created = await _invoiceService.CreateAsync(dialog.CreateRequest, _lifetime.Token);
            await ArchiveImportedLineSourcesAsync(
                created.Id,
                created.SupplierId,
                created.InvoiceDate,
                dialog.ImportedLineSourceFiles);
            await LoadAsync(created.Id);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Die Rechnung konnte nicht angelegt werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task EditSelectedAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not InvoiceRow row)
        {
            return;
        }
        try
        {
            SetBusy(true);
            var details = await _invoiceService.GetAsync(row.Id, _lifetime.Token);
            var suppliers = await _supplierService.SearchAsync(null, includeInactive: true, cancellationToken: _lifetime.Token);
            var allowed = suppliers.Where(item => item.IsActive || item.Id == details.SupplierId).ToArray();
            SetBusy(false);

            using var dialog = new InvoiceEditDialog(allowed, _invoiceLineImporter, details);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.UpdateRequest is null)
            {
                return;
            }

            SetBusy(true);
            var updated = await _invoiceService.UpdateAsync(dialog.UpdateRequest, _lifetime.Token);
            await ArchiveImportedLineSourcesAsync(
                updated.Id,
                updated.SupplierId,
                updated.InvoiceDate,
                dialog.ImportedLineSourceFiles);
            await LoadAsync(updated.Id);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Die Rechnung konnte nicht bearbeitet werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task ArchiveImportedLineSourcesAsync(
        Guid invoiceId,
        Guid supplierId,
        DateOnly invoiceDate,
        IReadOnlyList<string> sourceFiles)
    {
        foreach (var sourceFile in sourceFiles.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var imported = await _documentArchive.ImportAsync(
                    new ImportDocumentRequest(
                        sourceFile,
                        DocumentType.Other,
                        invoiceDate,
                        "CSV-Rechnungspositionsimport",
                        "Milestone 13: Quelldatei eines bestätigten Rechnungspositionsimports.",
                        supplierId),
                    _lifetime.Token);

                _ = await _invoiceService.LinkDocumentAsync(
                    invoiceId,
                    imported.Document.Id,
                    _lifetime.Token);
            }
            catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                // The invoice itself is already persisted at this point.
                // Report an archive/link problem explicitly instead of falsely
                // telling the user that saving the invoice failed.
                _logger.LogError(
                    exception,
                    "Invoice {InvoiceId} was saved, but CSV import source {SourceFile} could not be archived.",
                    invoiceId,
                    sourceFile);
                _notifications.ShowError(
                    "Rechnungen",
                    "Die Rechnung wurde gespeichert, aber die CSV-Importquelle konnte nicht "
                    + "vollständig archiviert/verknüpft werden."
                    + Environment.NewLine
                    + exception.Message);
            }
        }
    }

    private async Task LinkDocumentAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not InvoiceRow row)
        {
            _notifications.ShowError("Rechnungen", "Bitte zuerst eine Rechnung auswählen.");
            return;
        }

        try
        {
            SetBusy(true);
            var documents = await _documentArchive.SearchAsync(
                new DocumentSearchCriteria(null, null, null),
                _lifetime.Token);
            SetBusy(false);
            if (documents.Count == 0)
            {
                _notifications.ShowInformation("Rechnungen", "Im Dokumentenarchiv sind noch keine Dokumente vorhanden.");
                return;
            }

            using var dialog = new InvoiceDocumentSelectionDialog(documents);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.SelectedDocumentId is not Guid documentId)
            {
                return;
            }

            SetBusy(true);
            var created = await _invoiceService.LinkDocumentAsync(row.Id, documentId, _lifetime.Token);
            _notifications.ShowInformation(
                "Rechnungen",
                created ? "Das Dokument wurde mit der Rechnung verknüpft." : "Diese Dokumentverknüpfung existiert bereits.");
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Das Dokument konnte nicht verknüpft werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        UseWaitCursor = busy;
        _grid.Enabled = !busy;
    }

    private void ReportError(string message, Exception exception)
    {
        _logger.LogError(exception, "{Message}", message);
        _notifications.ShowError("Rechnungen", message + Environment.NewLine + exception.Message);
    }


    private static string PaymentStatusText(InvoicePaymentSummary payment)
    {
        if (payment.InvoiceStatus == InvoiceStatus.Cancelled)
        {
            return "Storniert";
        }

        if (payment.InvoiceStatus == InvoiceStatus.Draft)
        {
            return "Entwurf";
        }

        return payment.CoverageStatus switch
        {
            InvoicePaymentCoverageStatus.Open => $"Offen: {payment.OutstandingAmount:N2} {payment.CurrencyCode}",
            InvoicePaymentCoverageStatus.PartiallyPaid =>
                $"Teilbezahlt: {payment.PaidAmount:N2} / {payment.GrossAmount:N2} {payment.CurrencyCode}",
            InvoicePaymentCoverageStatus.Paid => $"Bezahlt: {payment.PaidAmount:N2} {payment.CurrencyCode}",
            _ => payment.CoverageStatus.ToString(),
        };
    }

    private static string StatusText(InvoiceStatus status)
        => status switch
        {
            InvoiceStatus.Draft => "Entwurf",
            InvoiceStatus.Open => "Offen",
            InvoiceStatus.Disputed => "In Klärung",
            InvoiceStatus.Cancelled => "Storniert",
            _ => status.ToString(),
        };

    private sealed record StatusOption(InvoiceStatus? Status, string DisplayText)
    {
        public override string ToString() => DisplayText;
    }

    private sealed record InvoiceRow(
        Guid Id,
        string InternalNumber,
        string Supplier,
        string ExternalNumber,
        string InvoiceDate,
        string DueDate,
        string Status,
        string Gross,
        int LineCount,
        string PaymentState);
}
