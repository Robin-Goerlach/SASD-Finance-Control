using System.Globalization;
using Sasd.FinanceControl.Application.Invoices;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Invoices;

/// <summary>
/// Modal editor for an incoming invoice header and its stable line items.
/// </summary>
public sealed class InvoiceEditDialog : Form
{
    private readonly InvoiceDetails? _existing;
    private readonly IInvoiceLineFileImporter _invoiceLineImporter;
    private readonly List<string> _importedLineSourceFiles = [];
    private readonly ComboBox _supplier = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _internalNumber = new() { ReadOnly = true };
    private readonly TextBox _externalNumber = new();
    private readonly DateTimePicker _invoiceDate = new() { Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _dueDate = OptionalDatePicker();
    private readonly DateTimePicker _serviceFrom = OptionalDatePicker();
    private readonly DateTimePicker _serviceTo = OptionalDatePicker();
    private readonly ComboBox _status = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _currency = new() { Text = "EUR", MaxLength = 3 };
    private readonly TextBox _notes = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Height = 65 };
    private readonly DataGridView _lineGrid = new();
    private readonly Label _totals = new() { AutoSize = true };
    private readonly List<InvoiceLineRequest> _lines = [];

    /// <summary>Initializes the invoice editor.</summary>
    public InvoiceEditDialog(
        IReadOnlyList<SupplierListItem> suppliers,
        IInvoiceLineFileImporter invoiceLineImporter,
        InvoiceDetails? existing = null)
    {
        ArgumentNullException.ThrowIfNull(suppliers);
        _invoiceLineImporter = invoiceLineImporter ?? throw new ArgumentNullException(nameof(invoiceLineImporter));
        _existing = existing;
        Text = existing is null ? "Rechnung anlegen" : $"Rechnung bearbeiten – {existing.InvoiceNumber}";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1050, 760);
        MinimumSize = new Size(900, 650);
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildUi();
        PopulateOptions(suppliers);
        if (existing is null)
        {
            _invoiceDate.Value = DateTime.Today;
            _dueDate.Checked = false;
            _serviceFrom.Checked = false;
            _serviceTo.Checked = false;
            _status.SelectedItem = _status.Items.Cast<StatusOption>().First(item => item.Status == InvoiceStatus.Open);
        }
        else
        {
            LoadExisting(existing);
        }
        RefreshLineGrid();
    }

    /// <summary>Gets the validated create request after OK for a new invoice.</summary>
    public CreateInvoiceRequest? CreateRequest { get; private set; }

    /// <summary>Gets the validated update request after OK for an existing invoice.</summary>
    public UpdateInvoiceRequest? UpdateRequest { get; private set; }

    /// <summary>
    /// Gets CSV source files whose rows were accepted into the current editor session.
    /// </summary>
    /// <remarks>
    /// The management view archives these files only after the invoice itself
    /// has been persisted successfully. This keeps the dialog free from
    /// infrastructure/document-storage responsibilities.
    /// </remarks>
    public IReadOnlyList<string> ImportedLineSourceFiles => _importedLineSourceFiles;

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            ColumnCount = 1,
            RowCount = 4,
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 4,
            RowCount = 5,
            Margin = new Padding(0, 0, 0, 10),
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        AddPair(header, 0, 0, "SASD-Nummer", _internalNumber);
        AddPair(header, 2, 0, "Lieferanten-Nr.", _externalNumber);
        AddPair(header, 0, 1, "Lieferant*", _supplier);
        AddPair(header, 2, 1, "Status*", _status);
        AddPair(header, 0, 2, "Rechnungsdatum*", _invoiceDate);
        AddPair(header, 2, 2, "Fällig am", _dueDate);
        AddPair(header, 0, 3, "Leistung von", _serviceFrom);
        AddPair(header, 2, 3, "Leistung bis", _serviceTo);
        AddPair(header, 0, 4, "Währung*", _currency);
        AddPair(header, 2, 4, "Notizen", _notes);
        root.Controls.Add(header, 0, 0);

        var lineArea = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        lineArea.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lineArea.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        var lineToolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        var add = new Button { Text = "Position hinzufügen", AutoSize = true };
        add.Click += (_, _) => AddLine();
        var import = new Button { Text = "CSV-Positionen importieren …", AutoSize = true };
        import.Click += async (_, _) => await ImportLinesAsync();
        var edit = new Button { Text = "Position bearbeiten", AutoSize = true };
        edit.Click += (_, _) => EditLine();
        var remove = new Button { Text = "Position entfernen", AutoSize = true };
        remove.Click += (_, _) => RemoveLine();
        lineToolbar.Controls.AddRange([add, import, edit, remove]);
        lineArea.Controls.Add(lineToolbar, 0, 0);
        ConfigureLineGrid();
        lineArea.Controls.Add(_lineGrid, 0, 1);
        root.Controls.Add(lineArea, 0, 1);

        _totals.Font = new Font(SystemFonts.MessageBoxFont ?? Control.DefaultFont, FontStyle.Bold);
        _totals.Margin = new Padding(0, 10, 0, 10);
        root.Controls.Add(_totals, 0, 2);

        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
        };
        var save = new Button { Text = "Speichern", AutoSize = true };
        save.Click += (_, _) => Save();
        var cancel = new Button { Text = "Abbrechen", AutoSize = true, DialogResult = DialogResult.Cancel };
        bottom.Controls.AddRange([save, cancel]);
        root.Controls.Add(bottom, 0, 3);
        AcceptButton = save;
        CancelButton = cancel;
        Controls.Add(root);
    }

    private void ConfigureLineGrid()
    {
        _lineGrid.Dock = DockStyle.Fill;
        _lineGrid.ReadOnly = true;
        _lineGrid.AllowUserToAddRows = false;
        _lineGrid.AllowUserToDeleteRows = false;
        _lineGrid.MultiSelect = false;
        _lineGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _lineGrid.AutoGenerateColumns = false;
        _lineGrid.RowHeadersVisible = false;
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pos.", DataPropertyName = nameof(LineRow.Position), Width = 50 });
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Beschreibung", DataPropertyName = nameof(LineRow.Description), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 220 });
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Menge", DataPropertyName = nameof(LineRow.Quantity), Width = 80 });
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Einheit", DataPropertyName = nameof(LineRow.Unit), Width = 75 });
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Einzel netto", DataPropertyName = nameof(LineRow.UnitPrice), Width = 105, DefaultCellStyle = RightAligned() });
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "USt. %", DataPropertyName = nameof(LineRow.TaxRate), Width = 70, DefaultCellStyle = RightAligned() });
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Netto", DataPropertyName = nameof(LineRow.Net), Width = 100, DefaultCellStyle = RightAligned() });
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Steuer", DataPropertyName = nameof(LineRow.Tax), Width = 95, DefaultCellStyle = RightAligned() });
        _lineGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Brutto", DataPropertyName = nameof(LineRow.Gross), Width = 105, DefaultCellStyle = RightAligned() });
        _lineGrid.CellDoubleClick += (_, args) => { if (args.RowIndex >= 0) EditLine(); };
    }

    private void PopulateOptions(IReadOnlyList<SupplierListItem> suppliers)
    {
        foreach (var supplier in suppliers)
        {
            _supplier.Items.Add(new SupplierOption(supplier.Id, $"{supplier.SupplierNumber} – {supplier.SupplierName}"));
        }
        if (_supplier.Items.Count > 0)
        {
            _supplier.SelectedIndex = 0;
        }

        _status.Items.AddRange([
            new StatusOption(InvoiceStatus.Draft, "Entwurf"),
            new StatusOption(InvoiceStatus.Open, "Offen"),
            new StatusOption(InvoiceStatus.Disputed, "In Klärung"),
            new StatusOption(InvoiceStatus.Cancelled, "Storniert"),
        ]);
        _status.SelectedIndex = 0;
    }

    private void LoadExisting(InvoiceDetails existing)
    {
        _internalNumber.Text = existing.InvoiceNumber;
        SelectSupplier(existing.SupplierId);
        _externalNumber.Text = existing.ExternalInvoiceNumber ?? string.Empty;
        _invoiceDate.Value = existing.InvoiceDate.ToDateTime(TimeOnly.MinValue);
        SetOptionalDate(_dueDate, existing.DueDate);
        SetOptionalDate(_serviceFrom, existing.ServicePeriodFrom);
        SetOptionalDate(_serviceTo, existing.ServicePeriodTo);
        _status.SelectedItem = _status.Items.Cast<StatusOption>().First(item => item.Status == existing.Status);
        _currency.Text = existing.CurrencyCode;
        _notes.Text = existing.Notes ?? string.Empty;
        _lines.AddRange(existing.Lines.Select(line => new InvoiceLineRequest(
            line.Id,
            line.Description,
            line.Quantity,
            line.Unit,
            line.UnitPriceNet,
            line.TaxRatePercent)));
    }

    private void AddLine()
    {
        using var dialog = new InvoiceLineDialog();
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.Result is not null)
        {
            _lines.Add(dialog.Result);
            RefreshLineGrid();
        }
    }

    private async Task ImportLinesAsync()
    {
        using var fileDialog = new OpenFileDialog
        {
            Title = "Rechnungspositionen aus CSV importieren",
            Filter = "CSV-Dateien (*.csv)|*.csv|Textdateien (*.txt)|*.txt|Alle Dateien (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false,
        };

        if (fileDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            UseWaitCursor = true;
            var preview = await _invoiceLineImporter.ParseAsync(fileDialog.FileName);
            UseWaitCursor = false;

            using var previewDialog = new InvoiceLineImportPreviewDialog(preview);
            if (previewDialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            if (_lines.Count > 0)
            {
                var choice = MessageBox.Show(
                    this,
                    "Es sind bereits Rechnungspositionen vorhanden.\n\n"
                    + "Ja = importierte Positionen anhängen\n"
                    + "Nein = vorhandene Positionen durch den Import ersetzen\n"
                    + "Abbrechen = nichts ändern",
                    "CSV-Rechnungsimport",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question);

                if (choice == DialogResult.Cancel)
                {
                    return;
                }

                if (choice == DialogResult.No)
                {
                    _lines.Clear();
                }
            }

            foreach (var row in preview.Rows)
            {
                // Imported rows are always new invoice lines. Existing stable
                // line IDs must never leak from an unrelated source file.
                _lines.Add(row.Line with { Id = null });
            }

            if (!_importedLineSourceFiles.Contains(
                    preview.SourceFilePath,
                    StringComparer.OrdinalIgnoreCase))
            {
                _importedLineSourceFiles.Add(preview.SourceFilePath);
            }

            RefreshLineGrid(_lines.Count - 1);
        }
        catch (Exception exception) when (exception is IOException
                                          or UnauthorizedAccessException
                                          or ArgumentException)
        {
            MessageBox.Show(
                this,
                exception.Message,
                "CSV-Rechnungsimport",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private void EditLine()
    {
        if (_lineGrid.CurrentRow?.DataBoundItem is not LineRow row || row.Index < 0 || row.Index >= _lines.Count)
        {
            return;
        }
        using var dialog = new InvoiceLineDialog(_lines[row.Index]);
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.Result is not null)
        {
            _lines[row.Index] = dialog.Result;
            RefreshLineGrid(row.Index);
        }
    }

    private void RemoveLine()
    {
        if (_lineGrid.CurrentRow?.DataBoundItem is not LineRow row || row.Index < 0 || row.Index >= _lines.Count)
        {
            return;
        }
        _lines.RemoveAt(row.Index);
        RefreshLineGrid(Math.Min(row.Index, _lines.Count - 1));
    }

    private void RefreshLineGrid(int selectIndex = -1)
    {
        var rows = new List<LineRow>(_lines.Count);
        decimal net = 0m;
        decimal tax = 0m;
        decimal gross = 0m;
        for (var index = 0; index < _lines.Count; index++)
        {
            var request = _lines[index];
            var line = request.Id is Guid id
                ? InvoiceLine.Revise(id, index + 1, request.Description, request.Quantity, request.Unit, request.UnitPriceNet, request.TaxRatePercent)
                : InvoiceLine.Create(index + 1, request.Description, request.Quantity, request.Unit, request.UnitPriceNet, request.TaxRatePercent);
            net += line.NetAmount;
            tax += line.TaxAmount;
            gross += line.GrossAmount;
            rows.Add(new LineRow(
                index,
                index + 1,
                line.Description,
                line.Quantity.ToString("G29", CultureInfo.CurrentCulture),
                line.Unit ?? string.Empty,
                line.UnitPriceNet.ToString("N2", CultureInfo.CurrentCulture),
                line.TaxRatePercent.ToString("G29", CultureInfo.CurrentCulture),
                line.NetAmount.ToString("N2", CultureInfo.CurrentCulture),
                line.TaxAmount.ToString("N2", CultureInfo.CurrentCulture),
                line.GrossAmount.ToString("N2", CultureInfo.CurrentCulture)));
        }
        _lineGrid.DataSource = rows;
        _lineGrid.ClearSelection();
        if (selectIndex >= 0 && selectIndex < _lineGrid.Rows.Count)
        {
            _lineGrid.Rows[selectIndex].Selected = true;
            _lineGrid.CurrentCell = _lineGrid.Rows[selectIndex].Cells[0];
        }
        _totals.Text = $"Summe: Netto {net:N2} {_currency.Text.Trim().ToUpperInvariant()}   |   Steuer {tax:N2}   |   Brutto {gross:N2}";
    }

    private void Save()
    {
        try
        {
            var supplierId = (_supplier.SelectedItem as SupplierOption)?.Id
                ?? throw new ArgumentException("Bitte einen Lieferanten auswählen.");
            var status = (_status.SelectedItem as StatusOption)?.Status
                ?? throw new ArgumentException("Bitte einen Rechnungsstatus auswählen.");
            var invoiceDate = DateOnly.FromDateTime(_invoiceDate.Value.Date);
            var dueDate = ReadOptionalDate(_dueDate);
            var serviceFrom = ReadOptionalDate(_serviceFrom);
            var serviceTo = ReadOptionalDate(_serviceTo);
            var currency = _currency.Text.Trim().ToUpperInvariant();

            // Validate the complete aggregate locally. The Application service
            // repeats the same validation at the authoritative use-case boundary.
            var validationLines = _lines.Select((line, index) => line.Id is Guid id
                ? InvoiceLine.Revise(id, index + 1, line.Description, line.Quantity, line.Unit, line.UnitPriceNet, line.TaxRatePercent)
                : InvoiceLine.Create(index + 1, line.Description, line.Quantity, line.Unit, line.UnitPriceNet, line.TaxRatePercent)).ToArray();
            _ = Invoice.Create(
                "VALIDATION",
                supplierId,
                NullIfWhiteSpace(_externalNumber.Text),
                invoiceDate,
                dueDate,
                serviceFrom,
                serviceTo,
                status,
                currency,
                NullIfWhiteSpace(_notes.Text),
                validationLines);

            if (_existing is null)
            {
                CreateRequest = new CreateInvoiceRequest(
                    supplierId,
                    NullIfWhiteSpace(_externalNumber.Text),
                    invoiceDate,
                    dueDate,
                    serviceFrom,
                    serviceTo,
                    status,
                    currency,
                    NullIfWhiteSpace(_notes.Text),
                    _lines.ToArray());
            }
            else
            {
                UpdateRequest = new UpdateInvoiceRequest(
                    _existing.Id,
                    supplierId,
                    NullIfWhiteSpace(_externalNumber.Text),
                    invoiceDate,
                    dueDate,
                    serviceFrom,
                    serviceTo,
                    status,
                    currency,
                    NullIfWhiteSpace(_notes.Text),
                    _lines.ToArray());
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (ArgumentException exception)
        {
            MessageBox.Show(this, exception.Message, "Rechnung", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SelectSupplier(Guid supplierId)
    {
        for (var index = 0; index < _supplier.Items.Count; index++)
        {
            if (_supplier.Items[index] is SupplierOption option && option.Id == supplierId)
            {
                _supplier.SelectedIndex = index;
                return;
            }
        }
    }

    private static DateTimePicker OptionalDatePicker()
        => new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true };

    private static DateOnly? ReadOptionalDate(DateTimePicker picker)
        => picker.Checked ? DateOnly.FromDateTime(picker.Value.Date) : null;

    private static void SetOptionalDate(DateTimePicker picker, DateOnly? value)
    {
        picker.Checked = value.HasValue;
        if (value is DateOnly date)
        {
            picker.Value = date.ToDateTime(TimeOnly.MinValue);
        }
    }

    private static void AddPair(TableLayoutPanel panel, int labelColumn, int row, string caption, Control control)
    {
        panel.Controls.Add(new Label
        {
            Text = caption + ":",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 7, 8, 4),
        }, labelColumn, row);
        control.Dock = DockStyle.Top;
        panel.Controls.Add(control, labelColumn + 1, row);
    }

    private static DataGridViewCellStyle RightAligned()
        => new() { Alignment = DataGridViewContentAlignment.MiddleRight };

    private static string? NullIfWhiteSpace(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record SupplierOption(Guid Id, string DisplayText)
    {
        public override string ToString() => DisplayText;
    }

    private sealed record StatusOption(InvoiceStatus Status, string DisplayText)
    {
        public override string ToString() => DisplayText;
    }

    private sealed record LineRow(
        int Index,
        int Position,
        string Description,
        string Quantity,
        string Unit,
        string UnitPrice,
        string TaxRate,
        string Net,
        string Tax,
        string Gross);
}
