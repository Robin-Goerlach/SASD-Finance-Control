using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Documents;

/// <summary>
/// Collects descriptive metadata before an immutable source file is imported.
/// </summary>
public sealed class DocumentImportDialog : Form
{
    private readonly ComboBox _documentTypeComboBox = new();
    private readonly DateTimePicker _documentDatePicker = new();
    private readonly TextBox _sourceTextBox = new();
    private readonly TextBox _notesTextBox = new();
    private readonly ComboBox _supplierComboBox = new();

    /// <summary>Initializes the import metadata dialog.</summary>
    public DocumentImportDialog(string originalFileName, IReadOnlyList<SupplierListItem> suppliers)
    {
        Text = "Dokument importieren";
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(620, 420);
        MinimumSize = new Size(560, 380);

        BuildUi(originalFileName, suppliers);
    }

    /// <summary>Gets the selected document type.</summary>
    public DocumentType SelectedDocumentType => ((DocumentTypeOption)_documentTypeComboBox.SelectedItem!).Value;

    /// <summary>Gets the optional business date.</summary>
    public DateOnly? DocumentDate => _documentDatePicker.Checked
        ? DateOnly.FromDateTime(_documentDatePicker.Value.Date)
        : null;

    /// <summary>Gets the optional source description.</summary>
    public string? DocumentSource => NullIfWhiteSpace(_sourceTextBox.Text);

    /// <summary>Gets optional internal notes.</summary>
    public string? Notes => NullIfWhiteSpace(_notesTextBox.Text);

    /// <summary>Gets the supplier selected for the initial semantic link.</summary>
    public Guid? SupplierId => (_supplierComboBox.SelectedItem as SupplierOption)?.Id;

    private void BuildUi(string originalFileName, IReadOnlyList<SupplierListItem> suppliers)
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 7,
            Padding = new Padding(14),
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        var fileNameLabel = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(430, 0),
            Text = originalFileName,
        };
        AddRow(root, 0, "Datei", fileNameLabel);

        _documentTypeComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _documentTypeComboBox.Items.AddRange(DocumentTypeOption.All.Cast<object>().ToArray());
        _documentTypeComboBox.SelectedItem = DocumentTypeOption.All.Single(option => option.Value == DocumentType.Other);
        AddRow(root, 1, "Dokumenttyp *", _documentTypeComboBox);

        _documentDatePicker.Format = DateTimePickerFormat.Short;
        _documentDatePicker.ShowCheckBox = true;
        _documentDatePicker.Checked = false;
        AddRow(root, 2, "Dokumentdatum", _documentDatePicker);

        _sourceTextBox.PlaceholderText = "z. B. Lieferantenportal, E-Mail, Papierpost";
        AddRow(root, 3, "Quelle", _sourceTextBox);

        _supplierComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _supplierComboBox.Items.Add(new SupplierOption(null, "(kein Lieferant)"));
        foreach (var supplier in suppliers.OrderBy(item => item.SupplierName, StringComparer.CurrentCultureIgnoreCase))
        {
            _supplierComboBox.Items.Add(new SupplierOption(
                supplier.Id,
                $"{supplier.SupplierNumber} – {supplier.SupplierName}"));
        }
        _supplierComboBox.SelectedIndex = 0;
        AddRow(root, 4, "Lieferant", _supplierComboBox);

        _notesTextBox.Multiline = true;
        _notesTextBox.ScrollBars = ScrollBars.Vertical;
        _notesTextBox.Height = 110;
        AddRow(root, 5, "Notizen", _notesTextBox);

        var buttons = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
        };
        var okButton = new Button { Text = "Importieren", AutoSize = true, DialogResult = DialogResult.OK };
        var cancelButton = new Button { Text = "Abbrechen", AutoSize = true, DialogResult = DialogResult.Cancel };
        buttons.Controls.Add(okButton);
        buttons.Controls.Add(cancelButton);
        root.Controls.Add(buttons, 1, 6);

        AcceptButton = okButton;
        CancelButton = cancelButton;
        Controls.Add(root);
    }

    private static void AddRow(TableLayoutPanel panel, int row, string caption, Control control)
    {
        panel.RowStyles.Add(new RowStyle(row == 5 ? SizeType.Percent : SizeType.AutoSize, row == 5 ? 100F : 0F));
        panel.Controls.Add(new Label
        {
            AutoSize = true,
            Text = caption,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 7, 8, 7),
        }, 0, row);
        control.Dock = row == 5 ? DockStyle.Fill : DockStyle.Top;
        control.Margin = new Padding(0, 3, 0, 6);
        panel.Controls.Add(control, 1, row);
    }

    private static string? NullIfWhiteSpace(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record DocumentTypeOption(DocumentType Value, string Label)
    {
        public static IReadOnlyList<DocumentTypeOption> All { get; } =
        [
            new(DocumentType.Other, "Sonstiges"),
            new(DocumentType.Invoice, "Rechnung"),
            new(DocumentType.Contract, "Vertrag"),
            new(DocumentType.BankStatement, "Kontoauszug"),
            new(DocumentType.Order, "Bestellung"),
            new(DocumentType.DeliveryNote, "Lieferschein"),
            new(DocumentType.Warranty, "Garantie"),
            new(DocumentType.Email, "E-Mail"),
            new(DocumentType.Offer, "Angebot"),
            new(DocumentType.Cancellation, "Kündigung"),
        ];

        public override string ToString() => Label;
    }

    private sealed record SupplierOption(Guid? Id, string Label)
    {
        public override string ToString() => Label;
    }
}
