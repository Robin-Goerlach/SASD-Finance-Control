using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.App.Presentation;
using Sasd.FinanceControl.App.Services;

namespace Sasd.FinanceControl.App.Views.MasterData;

/// <summary>
/// WinForms view for maintaining supplier master data introduced in Milestone 2.
/// </summary>
public sealed class SupplierMasterDataView : UserControl
{
    private readonly SupplierService _service;
    private readonly IUserNotificationService _notifications;
    private readonly ILogger<SupplierMasterDataView> _logger;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TextBox _searchTextBox = new();
    private readonly CheckBox _includeInactiveCheckBox = new();
    private readonly DataGridView _grid = new();
    private readonly TextBox _numberTextBox = new();
    private readonly TextBox _nameTextBox = new();
    private readonly TextBox _typeTextBox = new();
    private readonly TextBox _contactTextBox = new();
    private readonly TextBox _emailTextBox = new();
    private readonly TextBox _phoneTextBox = new();
    private readonly TextBox _websiteTextBox = new();
    private readonly TextBox _streetTextBox = new();
    private readonly TextBox _postalCodeTextBox = new();
    private readonly TextBox _cityTextBox = new();
    private readonly TextBox _countryCodeTextBox = new();
    private readonly TextBox _taxIdTextBox = new();
    private readonly TextBox _customerNumberTextBox = new();
    private readonly TextBox _paymentTermsTextBox = new();
    private readonly TextBox _notesTextBox = new();
    private readonly Button _saveButton = new();
    private readonly Button _activeButton = new();
    private readonly Label _listStatusLabel = new() { AutoSize = true, Margin = new Padding(8, 7, 0, 0) };
    private readonly EditorSession _editorSession = new();
    private readonly AsyncRequestGate _selectionRequests = new();
    private bool _selectedIsActive = true;
    private bool _loadingSelection;
    private bool _suppressFilterReload;

    /// <summary>Initializes the supplier view.</summary>
    public SupplierMasterDataView(
        SupplierService service,
        IUserNotificationService notifications,
        ILogger<SupplierMasterDataView> logger)
    {
        _service = service;
        _notifications = notifications;
        _logger = logger;

        Dock = DockStyle.Fill;
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildUi();
        _ = LoadSuppliersAsync();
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
            RowCount = 2,
            Padding = new Padding(0),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(0, 0, 0, 8),
        };
        _searchTextBox.Width = 280;
        _searchTextBox.PlaceholderText = "Nummer, Name, Typ, Kontakt, Ort …";
        _searchTextBox.KeyDown += async (_, args) =>
        {
            if (args.KeyCode == Keys.Enter)
            {
                args.SuppressKeyPress = true;
                await LoadSuppliersAsync();
            }
        };

        var searchButton = new Button { Text = "Suchen", AutoSize = true };
        searchButton.Click += async (_, _) => await LoadSuppliersAsync();
        _includeInactiveCheckBox.Text = "Inaktive anzeigen";
        _includeInactiveCheckBox.AutoSize = true;
        _includeInactiveCheckBox.CheckedChanged += async (_, _) =>
        {
            if (!_suppressFilterReload)
            {
                await LoadSuppliersAsync();
            }
        };
        var newButton = new Button { Text = "Neu", AutoSize = true };
        newButton.Click += (_, _) => BeginNewSupplier();
        toolbar.Controls.AddRange([
            _searchTextBox,
            searchButton,
            _includeInactiveCheckBox,
            newButton,
            _listStatusLabel,
        ]);
        root.Controls.Add(toolbar, 0, 0);

        var split = new SplitContainer
        {
            // SplitContainer validates minimum panel sizes and splitter distance
            // immediately. Give it a realistic construction size before those
            // properties are assigned; otherwise WinForms can throw while the
            // control still has its tiny designer default size. This fixes the
            // runtime navigation failure reported for master-data/banking pages.
            Size = new Size(900, 520),
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 520,
            Panel1MinSize = 350,
            Panel2MinSize = 360,
        };

        ConfigureGrid();
        split.Panel1.Controls.Add(_grid);
        split.Panel2.Controls.Add(CreateEditor());
        root.Controls.Add(split, 0, 1);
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
            HeaderText = "Nummer",
            DataPropertyName = nameof(SupplierListItem.SupplierNumber),
            Width = 105,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Lieferant",
            DataPropertyName = nameof(SupplierListItem.SupplierName),
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            MinimumWidth = 150,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Typ",
            DataPropertyName = nameof(SupplierListItem.SupplierType),
            Width = 110,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Ort",
            DataPropertyName = nameof(SupplierListItem.City),
            Width = 100,
        });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn
        {
            HeaderText = "Aktiv",
            DataPropertyName = nameof(SupplierListItem.IsActive),
            Width = 55,
        });
        _grid.SelectionChanged += async (_, _) => await LoadSelectedSupplierAsync();
    }

    private Control CreateEditor()
    {
        var editor = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            ColumnCount = 2,
            RowCount = 0,
            Padding = new Padding(12, 0, 0, 0),
        };
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125F));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        _numberTextBox.ReadOnly = true;
        AddEditorRow(editor, "Nummer", _numberTextBox);
        AddEditorRow(editor, "Name *", _nameTextBox);
        AddEditorRow(editor, "Typ *", _typeTextBox);
        AddEditorRow(editor, "Ansprechpartner", _contactTextBox);
        AddEditorRow(editor, "E-Mail", _emailTextBox);
        AddEditorRow(editor, "Telefon", _phoneTextBox);
        AddEditorRow(editor, "Website", _websiteTextBox);
        AddEditorRow(editor, "Straße", _streetTextBox);
        AddEditorRow(editor, "PLZ", _postalCodeTextBox);
        AddEditorRow(editor, "Ort", _cityTextBox);
        _countryCodeTextBox.MaxLength = 2;
        AddEditorRow(editor, "Land (ISO)", _countryCodeTextBox);
        AddEditorRow(editor, "USt./Steuer-ID", _taxIdTextBox);
        AddEditorRow(editor, "Kundennummer", _customerNumberTextBox);
        AddEditorRow(editor, "Zahlungsziel", _paymentTermsTextBox);
        _notesTextBox.Multiline = true;
        _notesTextBox.ScrollBars = ScrollBars.Vertical;
        _notesTextBox.Height = 80;
        AddEditorRow(editor, "Notizen", _notesTextBox);

        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        _saveButton.Text = "Speichern";
        _saveButton.AutoSize = true;
        _saveButton.Click += async (_, _) => await SaveAsync();
        _activeButton.Text = "Deaktivieren";
        _activeButton.AutoSize = true;
        _activeButton.Enabled = false;
        _activeButton.Click += async (_, _) => await ToggleActiveAsync();
        buttons.Controls.AddRange([_saveButton, _activeButton]);
        AddEditorRow(editor, string.Empty, buttons);

        var hint = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(500, 0),
            Text = "* Pflichtfeld. Löschen ist bewusst nicht vorgesehen; bestehende Lieferanten werden deaktiviert.",
        };
        AddEditorRow(editor, string.Empty, hint);
        return editor;
    }

    private static void AddEditorRow(TableLayoutPanel panel, string caption, Control control)
    {
        var row = panel.RowCount++;
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var label = new Label
        {
            AutoSize = true,
            Text = caption,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 8, 6),
        };
        control.Dock = DockStyle.Top;
        control.Margin = new Padding(0, 3, 0, 3);
        panel.Controls.Add(label, 0, row);
        panel.Controls.Add(control, 1, row);
    }

    private async Task<bool> LoadSuppliersAsync(Guid? selectId = null)
    {
        var selectedItemIsVisible = selectId is null;

        try
        {
            SetBusy(true);
            var items = await _service.SearchAsync(
                _searchTextBox.Text,
                _includeInactiveCheckBox.Checked,
                _lifetime.Token);

            _loadingSelection = true;
            _grid.DataSource = items.ToList();
            _grid.CurrentCell = null;
            _grid.ClearSelection();

            if (selectId is Guid id)
            {
                selectedItemIsVisible = false;
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    if (row.DataBoundItem is SupplierListItem item && item.Id == id)
                    {
                        row.Selected = true;
                        _grid.CurrentCell = row.Cells[0];
                        selectedItemIsVisible = true;
                        break;
                    }
                }
            }

            _listStatusLabel.Text = items.Count == 1
                ? "1 Lieferant angezeigt"
                : $"{items.Count} Lieferanten angezeigt";

            return selectedItemIsVisible;
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // Normal when the page is closed while an asynchronous read runs.
            return false;
        }
        catch (Exception exception)
        {
            ReportError("Lieferanten konnten nicht geladen werden.", exception);
            return false;
        }
        finally
        {
            _loadingSelection = false;
            SetBusy(false);
        }
    }

    private async Task LoadSelectedSupplierAsync()
    {
        if (_lifetime.IsCancellationRequested)
        {
            return;
        }

        if (_loadingSelection
            || _grid.SelectedRows.Count != 1
            || _grid.SelectedRows[0].DataBoundItem is not SupplierListItem item)
        {
            return;
        }

        var selectionVersion = _editorSession.BeginSelectionLoad();
        var request = _selectionRequests.Begin(_lifetime.Token);
        try
        {
            var details = await _service.GetAsync(item.Id, request.CancellationToken);
            if (!_selectionRequests.IsCurrent(request.Generation)
                || !_editorSession.TryCompleteSelectionLoad(selectionVersion, details.Id))
            {
                return;
            }

            ApplySupplierDetails(details);
        }
        catch (OperationCanceledException) when (request.CancellationToken.IsCancellationRequested)
        {
            // Expected when another row is selected or the user starts a new supplier.
        }
        catch (Exception exception)
        {
            if (_selectionRequests.IsCurrent(request.Generation))
            {
                ReportError("Der Lieferant konnte nicht geladen werden.", exception);
            }
        }
    }

    private void BeginNewSupplier()
    {
        // Create/Edit is explicit state now. This invalidates a supplier load
        // that may still be awaiting SQLite while the user presses "Neu".
        _selectionRequests.CancelCurrent();
        _editorSession.BeginCreate();
        _selectedIsActive = true;
        foreach (var textBox in GetEditorTextBoxes())
        {
            textBox.Clear();
        }

        _loadingSelection = true;
        try
        {
            _grid.CurrentCell = null;
            _grid.ClearSelection();
        }
        finally
        {
            _loadingSelection = false;
        }
        _activeButton.Enabled = false;
        _activeButton.Text = "Deaktivieren";
        _nameTextBox.Focus();
    }

    private async Task SaveAsync()
    {
        try
        {
            SetBusy(true);
            int? paymentTerms = null;
            if (!string.IsNullOrWhiteSpace(_paymentTermsTextBox.Text))
            {
                if (!int.TryParse(_paymentTermsTextBox.Text.Trim(), out var parsed))
                {
                    throw new ArgumentException("Das Zahlungsziel muss eine ganze Zahl in Tagen sein.");
                }

                paymentTerms = parsed;
            }

            Guid savedId;
            if (_editorSession.Mode == EditorMode.Edit && _editorSession.EntityId is Guid id)
            {
                var saved = await _service.UpdateAsync(
                    new UpdateSupplierRequest(
                        id,
                        _nameTextBox.Text,
                        _typeTextBox.Text,
                        NullIfWhiteSpace(_contactTextBox.Text),
                        NullIfWhiteSpace(_emailTextBox.Text),
                        NullIfWhiteSpace(_phoneTextBox.Text),
                        NullIfWhiteSpace(_websiteTextBox.Text),
                        NullIfWhiteSpace(_streetTextBox.Text),
                        NullIfWhiteSpace(_postalCodeTextBox.Text),
                        NullIfWhiteSpace(_cityTextBox.Text),
                        NullIfWhiteSpace(_countryCodeTextBox.Text),
                        NullIfWhiteSpace(_taxIdTextBox.Text),
                        NullIfWhiteSpace(_customerNumberTextBox.Text),
                        paymentTerms,
                        NullIfWhiteSpace(_notesTextBox.Text)),
                    _lifetime.Token);
                savedId = saved.Id;
            }
            else
            {
                var saved = await _service.CreateAsync(
                    new CreateSupplierRequest(
                        _nameTextBox.Text,
                        _typeTextBox.Text,
                        NullIfWhiteSpace(_contactTextBox.Text),
                        NullIfWhiteSpace(_emailTextBox.Text),
                        NullIfWhiteSpace(_phoneTextBox.Text),
                        NullIfWhiteSpace(_websiteTextBox.Text),
                        NullIfWhiteSpace(_streetTextBox.Text),
                        NullIfWhiteSpace(_postalCodeTextBox.Text),
                        NullIfWhiteSpace(_cityTextBox.Text),
                        NullIfWhiteSpace(_countryCodeTextBox.Text),
                        NullIfWhiteSpace(_taxIdTextBox.Text),
                        NullIfWhiteSpace(_customerNumberTextBox.Text),
                        paymentTerms,
                        NullIfWhiteSpace(_notesTextBox.Text)),
                    _lifetime.Token);
                savedId = saved.Id;
            }

            // Read the just-written row back through the Application service.
            // This separates a real persistence failure from a mere list-filter
            // issue and gives the UI an authoritative object to display.
            var persisted = await _service.GetAsync(savedId, _lifetime.Token);
            _editorSession.MarkSaved(savedId);

            var visibleWithCurrentFilter = await LoadSuppliersAsync(savedId);
            if (!visibleWithCurrentFilter)
            {
                // A supplier can be saved correctly while the current search
                // text hides it immediately afterwards. Clear only the filters
                // required to make the saved row visible, then reload once.
                _suppressFilterReload = true;
                try
                {
                    _searchTextBox.Clear();
                    if (!persisted.IsActive)
                    {
                        _includeInactiveCheckBox.Checked = true;
                    }
                }
                finally
                {
                    _suppressFilterReload = false;
                }

                await LoadSuppliersAsync(savedId);
            }

            ApplySupplierDetails(persisted);
            _listStatusLabel.Text = $"{persisted.SupplierNumber} wurde gespeichert und ist in der Datenbank vorhanden.";
            _logger.LogInformation(
                "Supplier {SupplierNumber} ({SupplierId}) saved and verified by read-back.",
                persisted.SupplierNumber,
                persisted.Id);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Der Lieferant konnte nicht gespeichert werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void ApplySupplierDetails(SupplierDetails details)
    {
        _selectedIsActive = details.IsActive;
        _numberTextBox.Text = details.SupplierNumber;
        _nameTextBox.Text = details.SupplierName;
        _typeTextBox.Text = details.SupplierType;
        _contactTextBox.Text = details.ContactPerson ?? string.Empty;
        _emailTextBox.Text = details.Email ?? string.Empty;
        _phoneTextBox.Text = details.Phone ?? string.Empty;
        _websiteTextBox.Text = details.Website ?? string.Empty;
        _streetTextBox.Text = details.Street ?? string.Empty;
        _postalCodeTextBox.Text = details.PostalCode ?? string.Empty;
        _cityTextBox.Text = details.City ?? string.Empty;
        _countryCodeTextBox.Text = details.CountryCode ?? string.Empty;
        _taxIdTextBox.Text = details.TaxId ?? string.Empty;
        _customerNumberTextBox.Text = details.CustomerNumber ?? string.Empty;
        _paymentTermsTextBox.Text = details.PaymentTermsDays?.ToString() ?? string.Empty;
        _notesTextBox.Text = details.Notes ?? string.Empty;
        UpdateActiveButton();
    }

    private async Task ToggleActiveAsync()
    {
        if (_editorSession.EntityId is not Guid id)
        {
            return;
        }

        try
        {
            SetBusy(true);
            await _service.SetActiveAsync(id, !_selectedIsActive, _lifetime.Token);
            _selectedIsActive = !_selectedIsActive;
            UpdateActiveButton();
            await LoadSuppliersAsync(_includeInactiveCheckBox.Checked || _selectedIsActive ? id : null);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Der Lieferantenstatus konnte nicht geändert werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private IEnumerable<TextBox> GetEditorTextBoxes()
    {
        yield return _numberTextBox;
        yield return _nameTextBox;
        yield return _typeTextBox;
        yield return _contactTextBox;
        yield return _emailTextBox;
        yield return _phoneTextBox;
        yield return _websiteTextBox;
        yield return _streetTextBox;
        yield return _postalCodeTextBox;
        yield return _cityTextBox;
        yield return _countryCodeTextBox;
        yield return _taxIdTextBox;
        yield return _customerNumberTextBox;
        yield return _paymentTermsTextBox;
        yield return _notesTextBox;
    }

    private void UpdateActiveButton()
    {
        _activeButton.Enabled = _editorSession.Mode == EditorMode.Edit && _editorSession.EntityId.HasValue;
        _activeButton.Text = _selectedIsActive ? "Deaktivieren" : "Aktivieren";
    }

    private void SetBusy(bool busy)
    {
        UseWaitCursor = busy;
        _saveButton.Enabled = !busy;
    }

    private void ReportError(string context, Exception exception)
    {
        _logger.LogError(exception, "{Context}", context);
        _notifications.ShowError("SASD Finance Control", context + Environment.NewLine + exception.Message);
    }

    private static string? NullIfWhiteSpace(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
