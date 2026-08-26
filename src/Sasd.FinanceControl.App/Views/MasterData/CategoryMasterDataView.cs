using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.Categories;
using Sasd.FinanceControl.App.Presentation;
using Sasd.FinanceControl.App.Services;

namespace Sasd.FinanceControl.App.Views.MasterData;

/// <summary>
/// WinForms view for maintaining the hierarchical financial category tree.
/// </summary>
public sealed class CategoryMasterDataView : UserControl
{
    private readonly CategoryService _service;
    private readonly IUserNotificationService _notifications;
    private readonly ILogger<CategoryMasterDataView> _logger;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TextBox _searchTextBox = new();
    private readonly CheckBox _includeInactiveCheckBox = new();
    private readonly DataGridView _grid = new();
    private readonly TextBox _nameTextBox = new();
    private readonly ComboBox _parentComboBox = new();
    private readonly TextBox _descriptionTextBox = new();
    private readonly Button _saveButton = new();
    private readonly Button _activeButton = new();
    private readonly EditorSession _editorSession = new();
    private bool _selectedIsActive = true;
    private bool _loadingSelection;

    /// <summary>Initializes the category view.</summary>
    public CategoryMasterDataView(
        CategoryService service,
        IUserNotificationService notifications,
        ILogger<CategoryMasterDataView> logger)
    {
        _service = service;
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
            RowCount = 2,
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
        _searchTextBox.PlaceholderText = "Kategorie oder Beschreibung …";
        _searchTextBox.KeyDown += async (_, args) =>
        {
            if (args.KeyCode == Keys.Enter)
            {
                args.SuppressKeyPress = true;
                await LoadCategoriesAsync();
            }
        };
        var searchButton = new Button { Text = "Suchen", AutoSize = true };
        searchButton.Click += async (_, _) => await LoadCategoriesAsync();
        _includeInactiveCheckBox.Text = "Inaktive anzeigen";
        _includeInactiveCheckBox.AutoSize = true;
        _includeInactiveCheckBox.CheckedChanged += async (_, _) => await LoadCategoriesAsync();
        var newButton = new Button { Text = "Neu", AutoSize = true };
        newButton.Click += (_, _) => BeginNewCategory();
        toolbar.Controls.AddRange([_searchTextBox, searchButton, _includeInactiveCheckBox, newButton]);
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
            Panel2MinSize = 320,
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
            HeaderText = "Kategorie",
            DataPropertyName = nameof(CategoryItem.Name),
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            MinimumWidth = 160,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Übergeordnet",
            DataPropertyName = nameof(CategoryItem.ParentName),
            Width = 170,
        });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn
        {
            HeaderText = "Aktiv",
            DataPropertyName = nameof(CategoryItem.IsActive),
            Width = 55,
        });
        _grid.SelectionChanged += (_, _) => LoadSelectedCategory();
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

        AddEditorRow(editor, "Name *", _nameTextBox);
        _parentComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        AddEditorRow(editor, "Übergeordnet", _parentComboBox);
        _descriptionTextBox.Multiline = true;
        _descriptionTextBox.ScrollBars = ScrollBars.Vertical;
        _descriptionTextBox.Height = 120;
        AddEditorRow(editor, "Beschreibung", _descriptionTextBox);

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
            Text = "Kategorien dürfen beliebig tief verschachtelt werden. Kreisbezüge werden beim Speichern verhindert. Projekte und Kostenstellen bleiben davon getrennte Fachobjekte.",
        };
        AddEditorRow(editor, string.Empty, hint);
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

    private async Task InitializeAsync()
    {
        try
        {
            await LoadParentOptionsAsync();
            await LoadCategoriesAsync();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Die Kategorienverwaltung konnte nicht initialisiert werden.", exception);
        }
    }

    private async Task LoadParentOptionsAsync(Guid? selectParentId = null)
    {
        var items = await _service.GetAllAsync(true, _lifetime.Token);
        var options = new List<ParentOption> { new(null, "(Keine – Hauptkategorie)") };
        options.AddRange(items.Select(item => new ParentOption(item.Id, item.Name + (item.IsActive ? string.Empty : " [inaktiv]"))));

        _parentComboBox.DataSource = options;
        var selected = options.FirstOrDefault(option => option.Id == selectParentId) ?? options[0];
        _parentComboBox.SelectedItem = selected;
    }

    private async Task LoadCategoriesAsync(Guid? selectId = null)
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
                    if (row.DataBoundItem is CategoryItem item && item.Id == id)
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
            ReportError("Kategorien konnten nicht geladen werden.", exception);
        }
        finally
        {
            _loadingSelection = false;
            SetBusy(false);
        }
    }

    private void LoadSelectedCategory()
    {
        if (_loadingSelection
            || _grid.SelectedRows.Count != 1
            || _grid.SelectedRows[0].DataBoundItem is not CategoryItem item)
        {
            return;
        }

        var selectionVersion = _editorSession.BeginSelectionLoad();
        if (!_editorSession.TryCompleteSelectionLoad(selectionVersion, item.Id))
        {
            return;
        }
        _selectedIsActive = item.IsActive;
        _nameTextBox.Text = item.Name;
        _descriptionTextBox.Text = item.Description ?? string.Empty;

        if (_parentComboBox.DataSource is List<ParentOption> options)
        {
            _parentComboBox.SelectedItem = options.FirstOrDefault(option => option.Id == item.ParentId) ?? options[0];
        }

        UpdateActiveButton();
    }

    private void BeginNewCategory()
    {
        _editorSession.BeginCreate();
        _selectedIsActive = true;
        _nameTextBox.Clear();
        _descriptionTextBox.Clear();
        if (_parentComboBox.Items.Count > 0)
        {
            _parentComboBox.SelectedIndex = 0;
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
        _nameTextBox.Focus();
    }

    private async Task SaveAsync()
    {
        try
        {
            SetBusy(true);
            var parentId = (_parentComboBox.SelectedItem as ParentOption)?.Id;
            Guid savedId;

            if (_editorSession.Mode == EditorMode.Edit && _editorSession.EntityId is Guid id)
            {
                var item = await _service.UpdateAsync(
                    new UpdateCategoryRequest(id, _nameTextBox.Text, NullIfWhiteSpace(_descriptionTextBox.Text), parentId),
                    _lifetime.Token);
                savedId = item.Id;
            }
            else
            {
                var item = await _service.CreateAsync(
                    new CreateCategoryRequest(_nameTextBox.Text, NullIfWhiteSpace(_descriptionTextBox.Text), parentId),
                    _lifetime.Token);
                savedId = item.Id;
            }

            _editorSession.MarkSaved(savedId);
            await LoadParentOptionsAsync(parentId);
            await LoadCategoriesAsync(savedId);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Die Kategorie konnte nicht gespeichert werden.", exception);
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
            await LoadParentOptionsAsync();
            await LoadCategoriesAsync(_includeInactiveCheckBox.Checked || _selectedIsActive ? id : null);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Der Kategorienstatus konnte nicht geändert werden.", exception);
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

    private sealed record ParentOption(Guid? Id, string Text)
    {
        public override string ToString() => Text;
    }
}
