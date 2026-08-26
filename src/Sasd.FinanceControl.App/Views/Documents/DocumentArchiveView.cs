using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.App.Services;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Documents;

/// <summary>
/// WinForms document archive for Milestone 3.
/// </summary>
/// <remarks>
/// The view never copies or hashes files itself. It only collects user intent
/// and delegates archive rules to <see cref="DocumentArchiveService"/>.
/// </remarks>
public sealed class DocumentArchiveView : UserControl
{
    private readonly DocumentArchiveService _documentService;
    private readonly SupplierService _supplierService;
    private readonly IUserNotificationService _notifications;
    private readonly ILogger<DocumentArchiveView> _logger;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TextBox _searchTextBox = new();
    private readonly ComboBox _typeFilterComboBox = new();
    private readonly ComboBox _supplierFilterComboBox = new();
    private readonly DataGridView _grid = new();
    private readonly Button _importButton = new();
    private readonly Button _detailsButton = new();
    private readonly Button _openButton = new();
    private readonly Button _verifyButton = new();
    private readonly Button _linkSupplierButton = new();
    private IReadOnlyList<SupplierListItem> _allSuppliers = [];
    private IReadOnlyList<SupplierListItem> _activeSuppliers = [];

    /// <summary>Initializes the document archive view.</summary>
    public DocumentArchiveView(
        DocumentArchiveService documentService,
        SupplierService supplierService,
        IUserNotificationService notifications,
        ILogger<DocumentArchiveView> logger)
    {
        _documentService = documentService;
        _supplierService = supplierService;
        _notifications = notifications;
        _logger = logger;

        Dock = DockStyle.Fill;
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildUi();
        _ = InitializeAsync();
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
            MaximumSize = new Size(980, 0),
            Text = "Milestone 3 archiviert Originaldateien in einem verwalteten, inhaltsadressierten Speicher. " +
                   "SHA-256 erkennt Dubletten; archivierte Dateien werden nicht überschrieben und vor dem Öffnen " +
                   "auf Integrität geprüft. Metadaten und Verknüpfungen bleiben davon getrennt.",
            Margin = new Padding(0, 0, 0, 10),
        }, 0, 0);

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Padding = new Padding(0, 0, 0, 8),
        };

        _searchTextBox.Width = 230;
        _searchTextBox.PlaceholderText = "Dateiname, Quelle, Notiz, Hash …";
        _searchTextBox.KeyDown += async (_, args) =>
        {
            if (args.KeyCode == Keys.Enter)
            {
                args.SuppressKeyPress = true;
                await LoadDocumentsAsync();
            }
        };

        _typeFilterComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _typeFilterComboBox.Width = 150;
        _typeFilterComboBox.Items.AddRange(DocumentTypeFilterOption.All.Cast<object>().ToArray());
        _typeFilterComboBox.SelectedIndex = 0;

        _supplierFilterComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _supplierFilterComboBox.Width = 250;

        var searchButton = new Button { Text = "Suchen", AutoSize = true };
        searchButton.Click += async (_, _) => await LoadDocumentsAsync();

        _importButton.Text = "Importieren …";
        _importButton.AutoSize = true;
        _importButton.Click += async (_, _) => await ImportAsync();

        _detailsButton.Text = "Details / Metadaten";
        _detailsButton.AutoSize = true;
        _detailsButton.Enabled = false;
        _detailsButton.Click += async (_, _) => await ShowDetailsAsync();

        _openButton.Text = "Öffnen";
        _openButton.AutoSize = true;
        _openButton.Enabled = false;
        _openButton.Click += async (_, _) => await OpenSelectedAsync();

        _verifyButton.Text = "Integrität prüfen";
        _verifyButton.AutoSize = true;
        _verifyButton.Enabled = false;
        _verifyButton.Click += async (_, _) => await VerifySelectedAsync();

        _linkSupplierButton.Text = "Lieferant verknüpfen …";
        _linkSupplierButton.AutoSize = true;
        _linkSupplierButton.Enabled = false;
        _linkSupplierButton.Click += async (_, _) => await LinkSupplierAsync();

        toolbar.Controls.AddRange([
            _searchTextBox,
            _typeFilterComboBox,
            _supplierFilterComboBox,
            searchButton,
            _importButton,
            _detailsButton,
            _openButton,
            _verifyButton,
            _linkSupplierButton,
        ]);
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
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Datum",
            DataPropertyName = nameof(DocumentRow.DocumentDate),
            Width = 90,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Typ",
            DataPropertyName = nameof(DocumentRow.DocumentType),
            Width = 115,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Originaldatei",
            DataPropertyName = nameof(DocumentRow.OriginalFileName),
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            MinimumWidth = 220,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Größe",
            DataPropertyName = nameof(DocumentRow.FileSize),
            Width = 90,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Quelle",
            DataPropertyName = nameof(DocumentRow.Source),
            Width = 150,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "SHA-256",
            DataPropertyName = nameof(DocumentRow.ShortHash),
            Width = 130,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Importiert",
            DataPropertyName = nameof(DocumentRow.ImportedAt),
            Width = 125,
        });
        _grid.SelectionChanged += (_, _) => UpdateSelectionButtons();
        _grid.CellDoubleClick += async (_, args) =>
        {
            if (args.RowIndex >= 0)
            {
                await ShowDetailsAsync();
            }
        };
    }

    private async Task InitializeAsync()
    {
        try
        {
            SetBusy(true);
            await ReloadSuppliersAsync().ConfigureAwait(true);
            await LoadDocumentsAsync().ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Das Dokumentenarchiv konnte nicht initialisiert werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task ReloadSuppliersAsync()
    {
        _allSuppliers = await _supplierService.SearchAsync(
            searchText: null,
            includeInactive: true,
            cancellationToken: _lifetime.Token);
        _activeSuppliers = _allSuppliers.Where(item => item.IsActive).ToArray();

        var selectedId = (_supplierFilterComboBox.SelectedItem as SupplierFilterOption)?.Id;
        _supplierFilterComboBox.BeginUpdate();
        try
        {
            _supplierFilterComboBox.Items.Clear();
            _supplierFilterComboBox.Items.Add(new SupplierFilterOption(null, "Alle Lieferanten"));
            foreach (var supplier in _allSuppliers.OrderBy(item => item.SupplierName, StringComparer.CurrentCultureIgnoreCase))
            {
                var inactiveSuffix = supplier.IsActive ? string.Empty : " [inaktiv]";
                _supplierFilterComboBox.Items.Add(new SupplierFilterOption(
                    supplier.Id,
                    $"{supplier.SupplierNumber} – {supplier.SupplierName}{inactiveSuffix}"));
            }

            var index = 0;
            if (selectedId is Guid id)
            {
                for (var i = 0; i < _supplierFilterComboBox.Items.Count; i++)
                {
                    if (_supplierFilterComboBox.Items[i] is SupplierFilterOption option && option.Id == id)
                    {
                        index = i;
                        break;
                    }
                }
            }
            _supplierFilterComboBox.SelectedIndex = index;
        }
        finally
        {
            _supplierFilterComboBox.EndUpdate();
        }
    }

    private async Task LoadDocumentsAsync(Guid? selectId = null)
    {
        try
        {
            SetBusy(true);
            var type = (_typeFilterComboBox.SelectedItem as DocumentTypeFilterOption)?.Value;
            var supplierId = (_supplierFilterComboBox.SelectedItem as SupplierFilterOption)?.Id;
            var documents = await _documentService.SearchAsync(
                new DocumentSearchCriteria(_searchTextBox.Text, type, supplierId),
                _lifetime.Token);

            _grid.DataSource = documents.Select(DocumentRow.From).ToList();
            _grid.ClearSelection();
            if (selectId is Guid id)
            {
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    if (row.DataBoundItem is DocumentRow item && item.Id == id)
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
            ReportError("Dokumente konnten nicht geladen werden.", exception);
        }
        finally
        {
            SetBusy(false);
            UpdateSelectionButtons();
        }
    }

    private async Task ImportAsync()
    {
        using var fileDialog = new OpenFileDialog
        {
            Title = "Geschäftsdokument auswählen",
            CheckFileExists = true,
            CheckPathExists = true,
            Multiselect = false,
            Filter = "Dokumente|*.pdf;*.xml;*.txt;*.csv;*.jpg;*.jpeg;*.png;*.tif;*.tiff;*.doc;*.docx;*.xls;*.xlsx;*.eml;*.html;*.htm;*.zip|Alle Dateien|*.*",
        };
        if (fileDialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await ReloadSuppliersAsync();
            var originalFileName = Path.GetFileName(fileDialog.FileName) ?? fileDialog.SafeFileName;
            using var metadataDialog = new DocumentImportDialog(originalFileName, _activeSuppliers);
            if (metadataDialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            SetBusy(true);
            var result = await _documentService.ImportAsync(
                new ImportDocumentRequest(
                    fileDialog.FileName,
                    metadataDialog.SelectedDocumentType,
                    metadataDialog.DocumentDate,
                    metadataDialog.DocumentSource,
                    metadataDialog.Notes,
                    metadataDialog.SupplierId),
                _lifetime.Token);

            var message = result.WasAlreadyArchived
                ? result.LinkCreated
                    ? "Die Datei war bereits identisch archiviert. Der vorhandene Datensatz wurde wiederverwendet und mit dem Lieferanten verknüpft."
                    : "Die Datei war bereits identisch archiviert. Der vorhandene Datensatz wurde wiederverwendet."
                : "Das Dokument wurde unveränderlich archiviert und mit SHA-256 registriert.";
            _notifications.ShowInformation("Dokumentenarchiv", message);
            await LoadDocumentsAsync(result.Document.Id);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (DocumentSourceFileException exception)
        {
            _notifications.ShowError("Dokumentenimport", exception.Message);
        }
        catch (Exception exception)
        {
            ReportError("Das Dokument konnte nicht importiert werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task ShowDetailsAsync()
    {
        var id = GetSelectedDocumentId();
        if (id is null)
        {
            return;
        }

        try
        {
            SetBusy(true);
            var details = await _documentService.GetDetailsAsync(id.Value, _lifetime.Token);
            using var dialog = new DocumentMetadataDialog(details);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            await _documentService.UpdateMetadataAsync(
                new UpdateDocumentMetadataRequest(
                    id.Value,
                    dialog.SelectedDocumentType,
                    dialog.DocumentDate,
                    dialog.DocumentSource,
                    dialog.Notes),
                _lifetime.Token);
            await LoadDocumentsAsync(id.Value);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Dokumentdetails konnten nicht verarbeitet werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task OpenSelectedAsync()
    {
        var id = GetSelectedDocumentId();
        if (id is null)
        {
            return;
        }

        try
        {
            SetBusy(true);
            var path = await _documentService.GetVerifiedOpenPathAsync(id.Value, _lifetime.Token);
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (DocumentIntegrityException exception)
        {
            _notifications.ShowError("Integritätsprüfung", exception.Message);
        }
        catch (Exception exception)
        {
            ReportError("Das archivierte Dokument konnte nicht geöffnet werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task VerifySelectedAsync()
    {
        var id = GetSelectedDocumentId();
        if (id is null)
        {
            return;
        }

        try
        {
            SetBusy(true);
            var result = await _documentService.VerifyIntegrityAsync(id.Value, _lifetime.Token);
            if (result.State == DocumentIntegrityState.Intact)
            {
                _notifications.ShowInformation("Integritätsprüfung", result.Message);
            }
            else
            {
                _notifications.ShowError("Integritätsprüfung", result.Message + Environment.NewLine + result.AbsolutePath);
            }
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Die Integrität konnte nicht geprüft werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task LinkSupplierAsync()
    {
        var id = GetSelectedDocumentId();
        if (id is null)
        {
            return;
        }

        try
        {
            await ReloadSuppliersAsync();
            if (_activeSuppliers.Count == 0)
            {
                _notifications.ShowInformation("Dokumentenarchiv", "Es ist kein aktiver Lieferant vorhanden.");
                return;
            }

            using var dialog = new SupplierSelectionDialog(_activeSuppliers);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            SetBusy(true);
            var created = await _documentService.AddSupplierLinkAsync(
                id.Value,
                dialog.SelectedSupplierId,
                _lifetime.Token);
            _notifications.ShowInformation(
                "Dokumentenarchiv",
                created ? "Die Lieferantenverknüpfung wurde angelegt." : "Diese Lieferantenverknüpfung besteht bereits.");
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Der Lieferant konnte nicht verknüpft werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private Guid? GetSelectedDocumentId()
        => _grid.CurrentRow?.DataBoundItem is DocumentRow row ? row.Id : null;

    private void SetBusy(bool busy)
    {
        UseWaitCursor = busy;
        _importButton.Enabled = !busy;
        _searchTextBox.Enabled = !busy;
        _typeFilterComboBox.Enabled = !busy;
        _supplierFilterComboBox.Enabled = !busy;
        if (!busy)
        {
            UpdateSelectionButtons();
        }
        else
        {
            _detailsButton.Enabled = false;
            _openButton.Enabled = false;
            _verifyButton.Enabled = false;
            _linkSupplierButton.Enabled = false;
        }
    }

    private void UpdateSelectionButtons()
    {
        var hasSelection = GetSelectedDocumentId() is not null && !UseWaitCursor;
        _detailsButton.Enabled = hasSelection;
        _openButton.Enabled = hasSelection;
        _verifyButton.Enabled = hasSelection;
        _linkSupplierButton.Enabled = hasSelection;
    }

    private void ReportError(string userMessage, Exception exception)
    {
        _logger.LogError(exception, "{UserMessage}", userMessage);
        _notifications.ShowError("SASD Finance Control", userMessage);
    }

    private sealed record DocumentRow(
        Guid Id,
        string DocumentDate,
        string DocumentType,
        string OriginalFileName,
        string FileSize,
        string? Source,
        string ShortHash,
        string ImportedAt)
    {
        public static DocumentRow From(DocumentListItem item)
            => new(
                item.Id,
                item.DocumentDate?.ToString("d") ?? string.Empty,
                DisplayDocumentType(item.DocumentType),
                item.OriginalFileName,
                FormatFileSize(item.FileSize),
                item.Source,
                item.Sha256Hash.Length > 16 ? item.Sha256Hash[..16] + "…" : item.Sha256Hash,
                item.ImportedAtUtc.LocalDateTime.ToString("g"));
    }

    private sealed record SupplierFilterOption(Guid? Id, string Label)
    {
        public override string ToString() => Label;
    }

    private sealed record DocumentTypeFilterOption(DocumentType? Value, string Label)
    {
        public static IReadOnlyList<DocumentTypeFilterOption> All { get; } =
        [
            new(null, "Alle Dokumenttypen"),
            new(DocumentType.Invoice, "Rechnung"),
            new(DocumentType.Contract, "Vertrag"),
            new(DocumentType.BankStatement, "Kontoauszug"),
            new(DocumentType.Order, "Bestellung"),
            new(DocumentType.DeliveryNote, "Lieferschein"),
            new(DocumentType.Warranty, "Garantie"),
            new(DocumentType.Email, "E-Mail"),
            new(DocumentType.Offer, "Angebot"),
            new(DocumentType.Cancellation, "Kündigung"),
            new(DocumentType.Other, "Sonstiges"),
        ];

        public override string ToString() => Label;
    }

    private static string DisplayDocumentType(DocumentType documentType)
        => documentType switch
        {
            DocumentType.Invoice => "Rechnung",
            DocumentType.Contract => "Vertrag",
            DocumentType.BankStatement => "Kontoauszug",
            DocumentType.Order => "Bestellung",
            DocumentType.DeliveryNote => "Lieferschein",
            DocumentType.Warranty => "Garantie",
            DocumentType.Email => "E-Mail",
            DocumentType.Offer => "Angebot",
            DocumentType.Cancellation => "Kündigung",
            _ => "Sonstiges",
        };

    private static string FormatFileSize(long bytes)
    {
        if (bytes >= 1024L * 1024L)
        {
            return $"{bytes / (1024D * 1024D):N2} MB";
        }

        if (bytes >= 1024L)
        {
            return $"{bytes / 1024D:N2} KB";
        }

        return $"{bytes:N0} B";
    }
}
