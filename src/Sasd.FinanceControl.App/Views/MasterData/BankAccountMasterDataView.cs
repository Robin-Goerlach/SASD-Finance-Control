using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.BankAccounts;
using Sasd.FinanceControl.App.Presentation;
using Sasd.FinanceControl.App.Services;

namespace Sasd.FinanceControl.App.Views.MasterData;

/// <summary>
/// WinForms view for bank-account master data. Transaction import is deliberately
/// deferred to the Banking milestone.
/// </summary>
public sealed class BankAccountMasterDataView : UserControl
{
    private readonly BankAccountService _service;
    private readonly IUserNotificationService _notifications;
    private readonly ILogger<BankAccountMasterDataView> _logger;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TextBox _searchTextBox = new();
    private readonly CheckBox _includeInactiveCheckBox = new();
    private readonly DataGridView _grid = new();
    private readonly TextBox _displayNameTextBox = new();
    private readonly TextBox _bankNameTextBox = new();
    private readonly TextBox _holderTextBox = new();
    private readonly TextBox _ibanTextBox = new();
    private readonly TextBox _bicTextBox = new();
    private readonly TextBox _currencyTextBox = new() { Text = "EUR" };
    private readonly TextBox _notesTextBox = new();
    private readonly Button _saveButton = new();
    private readonly Button _activeButton = new();
    private readonly EditorSession _editorSession = new();
    private bool _selectedIsActive = true;
    private bool _loadingSelection;

    /// <summary>Initializes the bank-account view.</summary>
    public BankAccountMasterDataView(
        BankAccountService service,
        IUserNotificationService notifications,
        ILogger<BankAccountMasterDataView> logger)
    {
        _service = service;
        _notifications = notifications;
        _logger = logger;

        Dock = DockStyle.Fill;
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildUi();
        _ = LoadAccountsAsync();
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
            MaximumSize = new Size(900, 0),
            Text = "Hier werden ausschließlich Bankkonto-Stammdaten gepflegt. Kontoauszüge und Umsätze werden im Banking-Arbeitsbereich unveränderlich importiert. Zugangsdaten, PIN/TAN oder API-Secrets werden niemals gespeichert.",
            Margin = new Padding(0, 0, 0, 10),
        }, 0, 0);

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(0, 0, 0, 8),
        };
        _searchTextBox.Width = 280;
        _searchTextBox.PlaceholderText = "Konto, Bank, Inhaber, IBAN, BIC …";
        _searchTextBox.KeyDown += async (_, args) =>
        {
            if (args.KeyCode == Keys.Enter)
            {
                args.SuppressKeyPress = true;
                await LoadAccountsAsync();
            }
        };
        var searchButton = new Button { Text = "Suchen", AutoSize = true };
        searchButton.Click += async (_, _) => await LoadAccountsAsync();
        _includeInactiveCheckBox.Text = "Inaktive anzeigen";
        _includeInactiveCheckBox.AutoSize = true;
        _includeInactiveCheckBox.CheckedChanged += async (_, _) => await LoadAccountsAsync();
        var newButton = new Button { Text = "Neu", AutoSize = true };
        newButton.Click += (_, _) => BeginNewAccount();
        toolbar.Controls.AddRange([_searchTextBox, searchButton, _includeInactiveCheckBox, newButton]);
        root.Controls.Add(toolbar, 0, 1);

        var split = new SplitContainer
        {
            // SplitContainer validates minimum panel sizes and splitter distance
            // immediately. Give it a realistic construction size before those
            // properties are assigned; otherwise WinForms can throw while the
            // control still has its tiny designer default size. This fixes the
            // runtime navigation failure reported for master-data/banking pages.
            Size = new Size(920, 520),
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 540,
            Panel1MinSize = 360,
            Panel2MinSize = 320,
        };
        ConfigureGrid();
        split.Panel1.Controls.Add(_grid);
        split.Panel2.Controls.Add(CreateEditor());
        root.Controls.Add(split, 0, 2);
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
            HeaderText = "Konto",
            DataPropertyName = nameof(BankAccountItem.DisplayName),
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            MinimumWidth = 130,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Bank",
            DataPropertyName = nameof(BankAccountItem.BankName),
            Width = 140,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "IBAN",
            DataPropertyName = nameof(BankAccountItem.Iban),
            Width = 190,
        });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn
        {
            HeaderText = "Aktiv",
            DataPropertyName = nameof(BankAccountItem.IsActive),
            Width = 55,
        });
        _grid.SelectionChanged += (_, _) => LoadSelectedAccount();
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
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        AddEditorRow(editor, "Bezeichnung *", _displayNameTextBox);
        AddEditorRow(editor, "Bank *", _bankNameTextBox);
        AddEditorRow(editor, "Inhaber *", _holderTextBox);
        AddEditorRow(editor, "IBAN *", _ibanTextBox);
        AddEditorRow(editor, "BIC", _bicTextBox);
        _currencyTextBox.MaxLength = 3;
        AddEditorRow(editor, "Währung *", _currencyTextBox);
        _notesTextBox.Multiline = true;
        _notesTextBox.ScrollBars = ScrollBars.Vertical;
        _notesTextBox.Height = 100;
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
        return editor;
    }

    private static void AddEditorRow(TableLayoutPanel panel, string caption, Control control)
    {
        var row = panel.RowCount++;
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(new Label
        {
            AutoSize = true,
            Text = caption,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 8, 6),
        }, 0, row);
        control.Dock = DockStyle.Top;
        control.Margin = new Padding(0, 3, 0, 3);
        panel.Controls.Add(control, 1, row);
    }

    private async Task LoadAccountsAsync(Guid? selectId = null)
    {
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
                foreach (DataGridViewRow row in _grid.Rows)
                {
                    if (row.DataBoundItem is BankAccountItem item && item.Id == id)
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
            ReportError("Bankkonten konnten nicht geladen werden.", exception);
        }
        finally
        {
            _loadingSelection = false;
            SetBusy(false);
        }
    }

    private void LoadSelectedAccount()
    {
        if (_loadingSelection
            || _grid.SelectedRows.Count != 1
            || _grid.SelectedRows[0].DataBoundItem is not BankAccountItem item)
        {
            return;
        }

        var selectionVersion = _editorSession.BeginSelectionLoad();
        if (!_editorSession.TryCompleteSelectionLoad(selectionVersion, item.Id))
        {
            return;
        }
        _selectedIsActive = item.IsActive;
        _displayNameTextBox.Text = item.DisplayName;
        _bankNameTextBox.Text = item.BankName;
        _holderTextBox.Text = item.AccountHolder;
        _ibanTextBox.Text = item.Iban;
        _bicTextBox.Text = item.Bic ?? string.Empty;
        _currencyTextBox.Text = item.CurrencyCode;
        _notesTextBox.Text = item.Notes ?? string.Empty;
        UpdateActiveButton();
    }

    private void BeginNewAccount()
    {
        _editorSession.BeginCreate();
        _selectedIsActive = true;
        _displayNameTextBox.Clear();
        _bankNameTextBox.Clear();
        _holderTextBox.Clear();
        _ibanTextBox.Clear();
        _bicTextBox.Clear();
        _currencyTextBox.Text = "EUR";
        _notesTextBox.Clear();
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
        _displayNameTextBox.Focus();
    }

    private async Task SaveAsync()
    {
        try
        {
            SetBusy(true);
            Guid savedId;
            if (_editorSession.Mode == EditorMode.Edit && _editorSession.EntityId is Guid id)
            {
                var item = await _service.UpdateAsync(
                    new UpdateBankAccountRequest(
                        id,
                        _displayNameTextBox.Text,
                        _bankNameTextBox.Text,
                        _holderTextBox.Text,
                        _ibanTextBox.Text,
                        NullIfWhiteSpace(_bicTextBox.Text),
                        _currencyTextBox.Text,
                        NullIfWhiteSpace(_notesTextBox.Text)),
                    _lifetime.Token);
                savedId = item.Id;
            }
            else
            {
                var item = await _service.CreateAsync(
                    new CreateBankAccountRequest(
                        _displayNameTextBox.Text,
                        _bankNameTextBox.Text,
                        _holderTextBox.Text,
                        _ibanTextBox.Text,
                        NullIfWhiteSpace(_bicTextBox.Text),
                        _currencyTextBox.Text,
                        NullIfWhiteSpace(_notesTextBox.Text)),
                    _lifetime.Token);
                savedId = item.Id;
            }

            _editorSession.MarkSaved(savedId);
            await LoadAccountsAsync(savedId);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Das Bankkonto konnte nicht gespeichert werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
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
            await LoadAccountsAsync(_includeInactiveCheckBox.Checked || _selectedIsActive ? id : null);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Der Bankkontostatus konnte nicht geändert werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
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
