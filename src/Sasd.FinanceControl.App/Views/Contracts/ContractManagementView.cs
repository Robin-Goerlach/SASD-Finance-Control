using System.Globalization;
using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.Contracts;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.App.Presentation;
using Sasd.FinanceControl.App.Services;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Contracts;

/// <summary>
/// WinForms work surface for contracts and subscriptions introduced in
/// Milestone 6.
/// </summary>
public sealed class ContractManagementView : UserControl
{
    private readonly ContractService _contractService;
    private readonly SupplierService _supplierService;
    private readonly DocumentArchiveService _documentArchiveService;
    private readonly IUserNotificationService _notifications;
    private readonly ILogger<ContractManagementView> _logger;
    private readonly CancellationTokenSource _lifetime = new();

    private readonly TextBox _searchTextBox = new();
    private readonly ComboBox _statusFilterCombo = new();
    private readonly CheckBox _includeEndedCheckBox = new();
    private readonly DataGridView _contractGrid = new();

    private readonly TextBox _numberTextBox = new();
    private readonly ComboBox _supplierCombo = new();
    private readonly TextBox _titleTextBox = new();
    private readonly TextBox _typeTextBox = new();
    private readonly TextBox _externalNumberTextBox = new();
    private readonly ComboBox _statusCombo = new();
    private readonly DateTimePicker _startDatePicker = new();
    private readonly DateTimePicker _endDatePicker = new();
    private readonly DateTimePicker _cancellationDeadlinePicker = new();
    private readonly TextBox _noticePeriodTextBox = new();
    private readonly CheckBox _autoRenewalCheckBox = new();
    private readonly TextBox _renewalMonthsTextBox = new();
    private readonly TextBox _expectedAmountTextBox = new();
    private readonly TextBox _currencyTextBox = new();
    private readonly ComboBox _frequencyCombo = new();
    private readonly DateTimePicker _firstPaymentPicker = new();
    private readonly TextBox _notesTextBox = new();
    private readonly Button _saveButton = new();
    private readonly DataGridView _projectionGrid = new();
    private readonly DataGridView _documentsGrid = new();
    private readonly Label _summaryLabel = new();

    private readonly EditorSession _editorSession = new();
    private readonly AsyncRequestGate _selectionRequests = new();
    private bool _loadingSelection;

    /// <summary>Initializes the contract management view.</summary>
    public ContractManagementView(
        ContractService contractService,
        SupplierService supplierService,
        DocumentArchiveService documentArchiveService,
        IUserNotificationService notifications,
        ILogger<ContractManagementView> logger)
    {
        _contractService = contractService;
        _supplierService = supplierService;
        _documentArchiveService = documentArchiveService;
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
            _selectionRequests.Dispose();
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

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(0, 0, 0, 8),
        };
        _searchTextBox.Width = 270;
        _searchTextBox.PlaceholderText = "Vertragsnr., Titel, Typ, Notiz …";
        _searchTextBox.KeyDown += async (_, args) =>
        {
            if (args.KeyCode == Keys.Enter)
            {
                args.SuppressKeyPress = true;
                await LoadContractsAsync();
            }
        };

        _statusFilterCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _statusFilterCombo.Width = 145;
        _statusFilterCombo.Items.AddRange(
        [
            new StatusFilterOption(null, "Alle Status"),
            new StatusFilterOption(ContractStatus.Draft, "Entwurf"),
            new StatusFilterOption(ContractStatus.Active, "Aktiv"),
            new StatusFilterOption(ContractStatus.NoticeGiven, "Gekündigt"),
            new StatusFilterOption(ContractStatus.Ended, "Beendet"),
        ]);
        _statusFilterCombo.SelectedIndex = 0;
        _statusFilterCombo.SelectedIndexChanged += async (_, _) => await LoadContractsAsync();

        _includeEndedCheckBox.Text = "Beendete anzeigen";
        _includeEndedCheckBox.AutoSize = true;
        _includeEndedCheckBox.CheckedChanged += async (_, _) => await LoadContractsAsync();

        var searchButton = new Button { Text = "Suchen", AutoSize = true };
        searchButton.Click += async (_, _) => await LoadContractsAsync();
        var newButton = new Button { Text = "Neu", AutoSize = true };
        newButton.Click += (_, _) => BeginNewContract();

        toolbar.Controls.AddRange([
            _searchTextBox,
            _statusFilterCombo,
            _includeEndedCheckBox,
            searchButton,
            newButton,
        ]);
        root.Controls.Add(toolbar, 0, 0);

        _summaryLabel.AutoSize = true;
        _summaryLabel.Padding = new Padding(0, 0, 0, 8);
        _summaryLabel.Text = "Verträge werden geladen …";
        root.Controls.Add(_summaryLabel, 0, 1);

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43F));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57F));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        ConfigureContractGrid();
        body.Controls.Add(_contractGrid, 0, 0);
        body.Controls.Add(CreateEditorTabs(), 1, 0);
        root.Controls.Add(body, 0, 2);
        Controls.Add(root);
    }

    private void ConfigureContractGrid()
    {
        _contractGrid.Dock = DockStyle.Fill;
        _contractGrid.ReadOnly = true;
        _contractGrid.AllowUserToAddRows = false;
        _contractGrid.AllowUserToDeleteRows = false;
        _contractGrid.MultiSelect = false;
        _contractGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _contractGrid.AutoGenerateColumns = false;
        _contractGrid.RowHeadersVisible = false;
        _contractGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nummer", DataPropertyName = nameof(ContractRow.Number), Width = 105 });
        _contractGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Vertrag", DataPropertyName = nameof(ContractRow.Title), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 150 });
        _contractGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Lieferant", DataPropertyName = nameof(ContractRow.Supplier), Width = 150 });
        _contractGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = nameof(ContractRow.Status), Width = 85 });
        _contractGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kündigung", DataPropertyName = nameof(ContractRow.Deadline), Width = 90 });
        _contractGrid.SelectionChanged += async (_, _) => await LoadSelectedContractAsync();
    }

    private Control CreateEditorTabs()
    {
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(12, 0, 0, 0),
        };

        var masterPage = new TabPage("Vertrag");
        masterPage.Controls.Add(CreateContractEditor());
        tabs.TabPages.Add(masterPage);

        var paymentsPage = new TabPage("Erwartete Zahlungen");
        paymentsPage.Controls.Add(CreateProjectionPanel());
        tabs.TabPages.Add(paymentsPage);

        var documentsPage = new TabPage("Dokumente");
        documentsPage.Controls.Add(CreateDocumentsPanel());
        tabs.TabPages.Add(documentsPage);

        return tabs;
    }

    private Control CreateContractEditor()
    {
        var editor = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            ColumnCount = 2,
            RowCount = 0,
            Padding = new Padding(12),
        };
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165F));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        _numberTextBox.ReadOnly = true;
        AddEditorRow(editor, "SASD-Nr.", _numberTextBox);
        _supplierCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        AddEditorRow(editor, "Lieferant *", _supplierCombo);
        AddEditorRow(editor, "Titel *", _titleTextBox);
        AddEditorRow(editor, "Vertragstyp *", _typeTextBox);
        AddEditorRow(editor, "Externe Nr.", _externalNumberTextBox);

        _statusCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _statusCombo.Items.AddRange(
        [
            new StatusOption(ContractStatus.Draft, "Entwurf"),
            new StatusOption(ContractStatus.Active, "Aktiv"),
            new StatusOption(ContractStatus.NoticeGiven, "Gekündigt"),
            new StatusOption(ContractStatus.Ended, "Beendet"),
        ]);
        _statusCombo.SelectedIndex = 1;
        AddEditorRow(editor, "Status", _statusCombo);

        ConfigureDatePicker(_startDatePicker, optional: false);
        AddEditorRow(editor, "Beginn *", _startDatePicker);
        ConfigureDatePicker(_endDatePicker, optional: true);
        AddEditorRow(editor, "Ende", _endDatePicker);
        ConfigureDatePicker(_cancellationDeadlinePicker, optional: true);
        AddEditorRow(editor, "Nächste Kündigung", _cancellationDeadlinePicker);
        AddEditorRow(editor, "Kündigungsfrist Tage", _noticePeriodTextBox);

        _autoRenewalCheckBox.Text = "Vertrag verlängert sich automatisch";
        _autoRenewalCheckBox.AutoSize = true;
        _autoRenewalCheckBox.CheckedChanged += (_, _) => UpdateScheduleControls();
        AddEditorRow(editor, "Verlängerung", _autoRenewalCheckBox);
        AddEditorRow(editor, "Verlängerung Monate", _renewalMonthsTextBox);

        AddEditorRow(editor, "Erwarteter Betrag", _expectedAmountTextBox);
        _currencyTextBox.MaxLength = 3;
        _currencyTextBox.Text = "EUR";
        AddEditorRow(editor, "Währung", _currencyTextBox);

        _frequencyCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _frequencyCombo.Items.AddRange(
        [
            new FrequencyOption(ContractPaymentFrequency.None, "Keine feste Zahlung"),
            new FrequencyOption(ContractPaymentFrequency.OneTime, "Einmalig"),
            new FrequencyOption(ContractPaymentFrequency.Monthly, "Monatlich"),
            new FrequencyOption(ContractPaymentFrequency.Quarterly, "Vierteljährlich"),
            new FrequencyOption(ContractPaymentFrequency.SemiAnnual, "Halbjährlich"),
            new FrequencyOption(ContractPaymentFrequency.Annual, "Jährlich"),
        ]);
        _frequencyCombo.SelectedIndex = 0;
        _frequencyCombo.SelectedIndexChanged += (_, _) => UpdateScheduleControls();
        AddEditorRow(editor, "Zahlungsrhythmus", _frequencyCombo);

        ConfigureDatePicker(_firstPaymentPicker, optional: true);
        AddEditorRow(editor, "Erste Zahlung", _firstPaymentPicker);

        _notesTextBox.Multiline = true;
        _notesTextBox.ScrollBars = ScrollBars.Vertical;
        _notesTextBox.Height = 90;
        AddEditorRow(editor, "Notizen", _notesTextBox);

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 8, 0, 8),
        };
        _saveButton.Text = "Speichern";
        _saveButton.AutoSize = true;
        _saveButton.Click += async (_, _) => await SaveAsync();
        buttonPanel.Controls.Add(_saveButton);
        AddEditorRow(editor, string.Empty, buttonPanel);

        UpdateScheduleControls();
        return editor;
    }

    private Control CreateProjectionPanel()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(12),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        var label = new Label
        {
            AutoSize = true,
            Text = "Vorschau der erwarteten Zahlungen für die nächsten 24 Monate. ",
            Padding = new Padding(0, 7, 8, 0),
        };
        var refresh = new Button { Text = "Vorschau aktualisieren", AutoSize = true };
        refresh.Click += async (_, _) => await LoadProjectionAsync();
        toolbar.Controls.Add(label);
        toolbar.Controls.Add(refresh);
        root.Controls.Add(toolbar, 0, 0);

        _projectionGrid.Dock = DockStyle.Fill;
        _projectionGrid.ReadOnly = true;
        _projectionGrid.AllowUserToAddRows = false;
        _projectionGrid.AllowUserToDeleteRows = false;
        _projectionGrid.AutoGenerateColumns = false;
        _projectionGrid.RowHeadersVisible = false;
        _projectionGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nr.", DataPropertyName = nameof(ProjectionRow.Sequence), Width = 55 });
        _projectionGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fällig", DataPropertyName = nameof(ProjectionRow.Date), Width = 100 });
        _projectionGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Betrag", DataPropertyName = nameof(ProjectionRow.Amount), Width = 130, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        root.Controls.Add(_projectionGrid, 0, 1);
        return root;
    }

    private Control CreateDocumentsPanel()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(12),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var linkButton = new Button { Text = "Archivdokument verknüpfen …", AutoSize = true };
        linkButton.Click += async (_, _) => await LinkDocumentAsync();
        root.Controls.Add(linkButton, 0, 0);

        _documentsGrid.Dock = DockStyle.Fill;
        _documentsGrid.ReadOnly = true;
        _documentsGrid.AllowUserToAddRows = false;
        _documentsGrid.AllowUserToDeleteRows = false;
        _documentsGrid.AutoGenerateColumns = false;
        _documentsGrid.RowHeadersVisible = false;
        _documentsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Datum", DataPropertyName = nameof(DocumentRow.Date), Width = 90 });
        _documentsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Typ", DataPropertyName = nameof(DocumentRow.Type), Width = 110 });
        _documentsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Datei", DataPropertyName = nameof(DocumentRow.FileName), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 220 });
        _documentsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "SHA-256", DataPropertyName = nameof(DocumentRow.Hash), Width = 125 });
        root.Controls.Add(_documentsGrid, 0, 1);
        return root;
    }

    private async Task InitializeAsync()
    {
        try
        {
            await LoadSuppliersAsync();
            await LoadContractsAsync();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Die Vertragsverwaltung konnte nicht initialisiert werden.", exception);
        }
    }

    private async Task LoadSuppliersAsync()
    {
        var suppliers = await _supplierService
            .SearchAsync(null, includeInactive: true, cancellationToken: _lifetime.Token);
        var selectedId = (_supplierCombo.SelectedItem as SupplierOption)?.Id;

        _supplierCombo.BeginUpdate();
        try
        {
            _supplierCombo.Items.Clear();
            foreach (var supplier in suppliers)
            {
                var suffix = supplier.IsActive ? string.Empty : " [inaktiv]";
                _supplierCombo.Items.Add(new SupplierOption(
                    supplier.Id,
                    $"{supplier.SupplierNumber} – {supplier.SupplierName}{suffix}",
                    supplier.IsActive));
            }

            if (_supplierCombo.Items.Count > 0)
            {
                _supplierCombo.SelectedIndex = 0;
            }

            if (selectedId is Guid id)
            {
                SelectSupplier(id);
            }
        }
        finally
        {
            _supplierCombo.EndUpdate();
        }
    }

    private async Task LoadContractsAsync(Guid? selectId = null)
    {
        try
        {
            var status = (_statusFilterCombo.SelectedItem as StatusFilterOption)?.Status;
            var items = await _contractService.SearchAsync(
                new ContractSearchCriteria(
                    _searchTextBox.Text,
                    null,
                    status,
                    _includeEndedCheckBox.Checked),
                _lifetime.Token);

            _loadingSelection = true;
            try
            {
                _contractGrid.DataSource = items
                    .Select(item => new ContractRow(
                        item.Id,
                        item.ContractNumber,
                        item.Title,
                        item.SupplierName,
                        ToStatusText(item.Status),
                        item.NextCancellationDeadline?.ToString("dd.MM.yyyy") ?? string.Empty))
                    .ToList();
                _contractGrid.CurrentCell = null;
                _contractGrid.ClearSelection();
            }
            finally
            {
                _loadingSelection = false;
            }

            var active = items.Count(item => item.Status == ContractStatus.Active);
            var notices = items.Count(item => item.Status == ContractStatus.NoticeGiven);
            var nextDeadline = items
                .Where(item => item.NextCancellationDeadline is not null)
                .Select(item => item.NextCancellationDeadline!.Value)
                .OrderBy(value => value)
                .FirstOrDefault();
            var deadlineText = nextDeadline == default
                ? "keine Frist"
                : $"nächste Frist {nextDeadline:dd.MM.yyyy}";
            _summaryLabel.Text = $"{items.Count} Verträge | {active} aktiv | {notices} gekündigt | {deadlineText}";

            if (selectId is Guid id)
            {
                _loadingSelection = true;
                try
                {
                    SelectContractRow(id);
                }
                finally
                {
                    _loadingSelection = false;
                }
            }
            else if (_contractGrid.Rows.Count == 0)
            {
                ClearEditor();
            }
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Verträge konnten nicht geladen werden.", exception);
        }
    }

    private async Task LoadSelectedContractAsync()
    {
        if (_lifetime.IsCancellationRequested)
        {
            return;
        }

        if (_loadingSelection
            || _contractGrid.SelectedRows.Count != 1
            || _contractGrid.SelectedRows[0].DataBoundItem is not ContractRow row)
        {
            return;
        }

        var selectionVersion = _editorSession.BeginSelectionLoad();
        var request = _selectionRequests.Begin(_lifetime.Token);
        try
        {
            var details = await _contractService.GetAsync(row.Id, request.CancellationToken);
            if (!_selectionRequests.IsCurrent(request.Generation)
                || !_editorSession.TryCompleteSelectionLoad(selectionVersion, details.Id))
            {
                return;
            }

            PopulateEditor(details);
            await LoadProjectionAsync();
        }
        catch (OperationCanceledException) when (request.CancellationToken.IsCancellationRequested)
        {
            // Expected when another row is selected or the user starts a new contract.
        }
        catch (Exception exception)
        {
            if (_selectionRequests.IsCurrent(request.Generation))
            {
                ReportError("Der Vertrag konnte nicht geladen werden.", exception);
            }
        }
    }

    private void PopulateEditor(ContractDetails details)
    {
        _numberTextBox.Text = details.ContractNumber;
        SelectSupplier(details.SupplierId);
        _titleTextBox.Text = details.Title;
        _typeTextBox.Text = details.ContractType;
        _externalNumberTextBox.Text = details.ExternalContractNumber ?? string.Empty;
        SelectStatus(details.Status);
        SetDate(_startDatePicker, details.StartDate);
        SetOptionalDate(_endDatePicker, details.EndDate);
        SetOptionalDate(_cancellationDeadlinePicker, details.NextCancellationDeadline);
        _noticePeriodTextBox.Text = details.NoticePeriodDays?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        _autoRenewalCheckBox.Checked = details.AutoRenewal;
        _renewalMonthsTextBox.Text = details.RenewalPeriodMonths?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        _expectedAmountTextBox.Text = details.ExpectedAmount?.ToString("0.00", CultureInfo.CurrentCulture) ?? string.Empty;
        _currencyTextBox.Text = details.CurrencyCode;
        SelectFrequency(details.PaymentFrequency);
        SetOptionalDate(_firstPaymentPicker, details.FirstExpectedPaymentDate);
        _notesTextBox.Text = details.Notes ?? string.Empty;
        _documentsGrid.DataSource = details.Documents
            .Select(document => new DocumentRow(
                document.DocumentDate?.ToString("dd.MM.yyyy") ?? string.Empty,
                document.DocumentType.ToString(),
                document.OriginalFileName,
                document.Sha256Hash[..Math.Min(12, document.Sha256Hash.Length)] + "…"))
            .ToList();
        UpdateScheduleControls();
    }

    private void BeginNewContract()
    {
        _selectionRequests.CancelCurrent();
        _editorSession.BeginCreate();
        _numberTextBox.Clear();
        _titleTextBox.Clear();
        _typeTextBox.Clear();
        _externalNumberTextBox.Clear();
        _statusCombo.SelectedIndex = 1;
        _startDatePicker.Value = DateTime.Today;
        _endDatePicker.Checked = false;
        _cancellationDeadlinePicker.Checked = false;
        _noticePeriodTextBox.Clear();
        _autoRenewalCheckBox.Checked = false;
        _renewalMonthsTextBox.Clear();
        _expectedAmountTextBox.Clear();
        _currencyTextBox.Text = "EUR";
        _frequencyCombo.SelectedIndex = 0;
        _firstPaymentPicker.Checked = false;
        _notesTextBox.Clear();
        _documentsGrid.DataSource = null;
        _projectionGrid.DataSource = null;
        _loadingSelection = true;
        try
        {
            _contractGrid.CurrentCell = null;
            _contractGrid.ClearSelection();
        }
        finally
        {
            _loadingSelection = false;
        }
        UpdateScheduleControls();
        _titleTextBox.Focus();
    }

    private async Task SaveAsync()
    {
        try
        {
            SetBusy(true);
            var supplier = _supplierCombo.SelectedItem as SupplierOption
                ?? throw new ArgumentException("Bitte einen Lieferanten auswählen.");
            var status = (_statusCombo.SelectedItem as StatusOption)?.Status
                ?? ContractStatus.Active;
            var frequency = (_frequencyCombo.SelectedItem as FrequencyOption)?.Frequency
                ?? ContractPaymentFrequency.None;

            var noticeDays = ParseOptionalInt(_noticePeriodTextBox.Text, "Die Kündigungsfrist");
            int? renewalMonths = _autoRenewalCheckBox.Checked
                ? ParseRequiredInt(_renewalMonthsTextBox.Text, "Die Verlängerungsdauer")
                : null;

            decimal? amount = null;
            DateOnly? firstPaymentDate = null;
            if (frequency != ContractPaymentFrequency.None)
            {
                if (!decimal.TryParse(
                    _expectedAmountTextBox.Text.Trim(),
                    NumberStyles.Number,
                    CultureInfo.CurrentCulture,
                    out var parsedAmount))
                {
                    throw new ArgumentException("Der erwartete Betrag ist keine gültige Zahl.");
                }

                amount = parsedAmount;
                firstPaymentDate = ReadOptionalDate(_firstPaymentPicker)
                    ?? throw new ArgumentException("Bitte das Datum der ersten erwarteten Zahlung angeben.");
            }

            var requestValues = new ContractRequestValues(
                supplier.Id,
                _titleTextBox.Text,
                _typeTextBox.Text,
                NullIfWhiteSpace(_externalNumberTextBox.Text),
                status,
                DateOnly.FromDateTime(_startDatePicker.Value.Date),
                ReadOptionalDate(_endDatePicker),
                ReadOptionalDate(_cancellationDeadlinePicker),
                noticeDays,
                _autoRenewalCheckBox.Checked,
                renewalMonths,
                amount,
                _currencyTextBox.Text,
                frequency,
                firstPaymentDate,
                NullIfWhiteSpace(_notesTextBox.Text));

            ContractDetails saved;
            if (_editorSession.Mode == EditorMode.Edit && _editorSession.EntityId is Guid id)
            {
                saved = await _contractService.UpdateAsync(
                    new UpdateContractRequest(
                        id,
                        requestValues.SupplierId,
                        requestValues.Title,
                        requestValues.ContractType,
                        requestValues.ExternalContractNumber,
                        requestValues.Status,
                        requestValues.StartDate,
                        requestValues.EndDate,
                        requestValues.NextCancellationDeadline,
                        requestValues.NoticePeriodDays,
                        requestValues.AutoRenewal,
                        requestValues.RenewalPeriodMonths,
                        requestValues.ExpectedAmount,
                        requestValues.CurrencyCode,
                        requestValues.PaymentFrequency,
                        requestValues.FirstExpectedPaymentDate,
                        requestValues.Notes),
                    _lifetime.Token);
            }
            else
            {
                saved = await _contractService.CreateAsync(
                    new CreateContractRequest(
                        requestValues.SupplierId,
                        requestValues.Title,
                        requestValues.ContractType,
                        requestValues.ExternalContractNumber,
                        requestValues.Status,
                        requestValues.StartDate,
                        requestValues.EndDate,
                        requestValues.NextCancellationDeadline,
                        requestValues.NoticePeriodDays,
                        requestValues.AutoRenewal,
                        requestValues.RenewalPeriodMonths,
                        requestValues.ExpectedAmount,
                        requestValues.CurrencyCode,
                        requestValues.PaymentFrequency,
                        requestValues.FirstExpectedPaymentDate,
                        requestValues.Notes),
                    _lifetime.Token);
            }

            _editorSession.MarkSaved(saved.Id);
            await LoadContractsAsync(saved.Id);
            PopulateEditor(saved);
            await LoadProjectionAsync();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Der Vertrag konnte nicht gespeichert werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task LoadProjectionAsync()
    {
        if (_editorSession.EntityId is not Guid contractId)
        {
            _projectionGrid.DataSource = null;
            return;
        }

        try
        {
            var from = DateOnly.FromDateTime(DateTime.Today);
            var through = from.AddMonths(24);
            var items = await _contractService.ProjectExpectedPaymentsAsync(
                contractId,
                from,
                through,
                _lifetime.Token);
            _projectionGrid.DataSource = items
                .Select(item => new ProjectionRow(
                    item.SequenceNumber,
                    item.DueDate.ToString("dd.MM.yyyy"),
                    $"{item.Amount:N2} {item.CurrencyCode}"))
                .ToList();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Die Zahlungsvorschau konnte nicht berechnet werden.", exception);
        }
    }

    private async Task LinkDocumentAsync()
    {
        if (_editorSession.EntityId is not Guid contractId)
        {
            _notifications.ShowError("Verträge", "Bitte zuerst einen gespeicherten Vertrag auswählen.");
            return;
        }

        try
        {
            var documents = await _documentArchiveService.SearchAsync(
                new DocumentSearchCriteria(null, null, null),
                _lifetime.Token);
            if (documents.Count == 0)
            {
                _notifications.ShowInformation(
                    "Verträge",
                    "Im Dokumentenarchiv befinden sich noch keine Dokumente.");
                return;
            }

            using var dialog = new ContractDocumentSelectionDialog(documents);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK ||
                dialog.SelectedDocumentId is not Guid documentId)
            {
                return;
            }

            var created = await _contractService.LinkDocumentAsync(
                contractId,
                documentId,
                _lifetime.Token);
            _notifications.ShowInformation(
                "Verträge",
                created
                    ? "Das Dokument wurde mit dem Vertrag verknüpft."
                    : "Diese Dokumentverknüpfung bestand bereits.");

            var details = await _contractService.GetAsync(contractId, _lifetime.Token);
            PopulateEditor(details);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Das Dokument konnte nicht verknüpft werden.", exception);
        }
    }

    private void ClearEditor()
    {
        _editorSession.Clear();
        _numberTextBox.Clear();
        _titleTextBox.Clear();
        _typeTextBox.Clear();
        _externalNumberTextBox.Clear();
        _notesTextBox.Clear();
        _documentsGrid.DataSource = null;
        _projectionGrid.DataSource = null;
    }

    private void UpdateScheduleControls()
    {
        var hasFrequency = (_frequencyCombo.SelectedItem as FrequencyOption)?.Frequency
            != ContractPaymentFrequency.None;
        _expectedAmountTextBox.Enabled = hasFrequency;
        _currencyTextBox.Enabled = hasFrequency;
        _firstPaymentPicker.Enabled = hasFrequency;
        if (!hasFrequency)
        {
            _expectedAmountTextBox.Clear();
            _firstPaymentPicker.Checked = false;
        }

        _renewalMonthsTextBox.Enabled = _autoRenewalCheckBox.Checked;
        if (!_autoRenewalCheckBox.Checked)
        {
            _renewalMonthsTextBox.Clear();
        }
    }

    private void SelectContractRow(Guid id)
    {
        foreach (DataGridViewRow row in _contractGrid.Rows)
        {
            if (row.DataBoundItem is ContractRow item && item.Id == id)
            {
                row.Selected = true;
                _contractGrid.CurrentCell = row.Cells[0];
                return;
            }
        }
    }

    private void SelectSupplier(Guid id)
    {
        for (var index = 0; index < _supplierCombo.Items.Count; index++)
        {
            if (_supplierCombo.Items[index] is SupplierOption option && option.Id == id)
            {
                _supplierCombo.SelectedIndex = index;
                return;
            }
        }
    }

    private void SelectStatus(ContractStatus status)
    {
        for (var index = 0; index < _statusCombo.Items.Count; index++)
        {
            if (_statusCombo.Items[index] is StatusOption option && option.Status == status)
            {
                _statusCombo.SelectedIndex = index;
                return;
            }
        }
    }

    private void SelectFrequency(ContractPaymentFrequency frequency)
    {
        for (var index = 0; index < _frequencyCombo.Items.Count; index++)
        {
            if (_frequencyCombo.Items[index] is FrequencyOption option && option.Frequency == frequency)
            {
                _frequencyCombo.SelectedIndex = index;
                return;
            }
        }
    }

    private static void ConfigureDatePicker(DateTimePicker picker, bool optional)
    {
        picker.Format = DateTimePickerFormat.Custom;
        picker.CustomFormat = "dd.MM.yyyy";
        picker.ShowCheckBox = optional;
        if (optional)
        {
            picker.Checked = false;
        }
    }

    private static void SetDate(DateTimePicker picker, DateOnly value)
    {
        picker.Value = value.ToDateTime(TimeOnly.MinValue);
        picker.Checked = true;
    }

    private static void SetOptionalDate(DateTimePicker picker, DateOnly? value)
    {
        if (value is DateOnly date)
        {
            picker.Value = date.ToDateTime(TimeOnly.MinValue);
            picker.Checked = true;
        }
        else
        {
            picker.Checked = false;
        }
    }

    private static DateOnly? ReadOptionalDate(DateTimePicker picker)
        => picker.ShowCheckBox && !picker.Checked
            ? null
            : DateOnly.FromDateTime(picker.Value.Date);

    private static int? ParseOptionalInt(string text, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return ParseRequiredInt(text, fieldName);
    }

    private static int ParseRequiredInt(string text, string fieldName)
    {
        if (!int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var value))
        {
            throw new ArgumentException($"{fieldName} muss eine ganze Zahl sein.");
        }

        return value;
    }

    private static void AddEditorRow(TableLayoutPanel panel, string labelText, Control control)
    {
        var row = panel.RowCount++;
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var label = new Label
        {
            AutoSize = true,
            Text = labelText,
            Padding = new Padding(0, 7, 8, 0),
            Anchor = AnchorStyles.Left,
        };
        control.Dock = DockStyle.Top;
        control.Margin = new Padding(0, 3, 0, 3);
        panel.Controls.Add(label, 0, row);
        panel.Controls.Add(control, 1, row);
    }

    private void SetBusy(bool busy)
    {
        UseWaitCursor = busy;
        _saveButton.Enabled = !busy;
    }

    private void ReportError(string context, Exception exception)
    {
        _logger.LogError(exception, "{Context}", context);
        _notifications.ShowError(
            "SASD Finance Control",
            context + Environment.NewLine + exception.Message);
    }

    private static string? NullIfWhiteSpace(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string ToStatusText(ContractStatus status)
        => status switch
        {
            ContractStatus.Draft => "Entwurf",
            ContractStatus.Active => "Aktiv",
            ContractStatus.NoticeGiven => "Gekündigt",
            ContractStatus.Ended => "Beendet",
            _ => status.ToString(),
        };

    private sealed record ContractRow(
        Guid Id,
        string Number,
        string Title,
        string Supplier,
        string Status,
        string Deadline);

    private sealed record ProjectionRow(int Sequence, string Date, string Amount);

    private sealed record DocumentRow(string Date, string Type, string FileName, string Hash);

    private sealed record SupplierOption(Guid Id, string DisplayText, bool IsActive)
    {
        public override string ToString() => DisplayText;
    }

    private sealed record StatusOption(ContractStatus Status, string DisplayText)
    {
        public override string ToString() => DisplayText;
    }

    private sealed record StatusFilterOption(ContractStatus? Status, string DisplayText)
    {
        public override string ToString() => DisplayText;
    }

    private sealed record FrequencyOption(ContractPaymentFrequency Frequency, string DisplayText)
    {
        public override string ToString() => DisplayText;
    }

    private sealed record ContractRequestValues(
        Guid SupplierId,
        string Title,
        string ContractType,
        string? ExternalContractNumber,
        ContractStatus Status,
        DateOnly StartDate,
        DateOnly? EndDate,
        DateOnly? NextCancellationDeadline,
        int? NoticePeriodDays,
        bool AutoRenewal,
        int? RenewalPeriodMonths,
        decimal? ExpectedAmount,
        string CurrencyCode,
        ContractPaymentFrequency PaymentFrequency,
        DateOnly? FirstExpectedPaymentDate,
        string? Notes);
}
