using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Documents;

/// <summary>
/// Displays immutable file identity and allows correction of descriptive
/// metadata only.
/// </summary>
public sealed class DocumentMetadataDialog : Form
{
    private readonly ComboBox _documentTypeComboBox = new();
    private readonly DateTimePicker _documentDatePicker = new();
    private readonly TextBox _sourceTextBox = new();
    private readonly TextBox _notesTextBox = new();

    /// <summary>Initializes the metadata editor.</summary>
    public DocumentMetadataDialog(DocumentDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);
        Text = "Dokumentdetails";
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(720, 610);
        MinimumSize = new Size(640, 560);

        BuildUi(details);
    }

    /// <summary>Gets the selected document type.</summary>
    public DocumentType SelectedDocumentType => ((DocumentTypeOption)_documentTypeComboBox.SelectedItem!).Value;

    /// <summary>Gets the optional corrected document date.</summary>
    public DateOnly? DocumentDate => _documentDatePicker.Checked
        ? DateOnly.FromDateTime(_documentDatePicker.Value.Date)
        : null;

    /// <summary>Gets the corrected source text.</summary>
    public string? DocumentSource => NullIfWhiteSpace(_sourceTextBox.Text);

    /// <summary>Gets the corrected notes.</summary>
    public string? Notes => NullIfWhiteSpace(_notesTextBox.Text);

    private void BuildUi(DocumentDetails details)
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            ColumnCount = 2,
            RowCount = 0,
            Padding = new Padding(14),
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        AddReadOnlyRow(root, "Originaldatei", details.OriginalFileName);
        AddReadOnlyRow(root, "Archivdatei", details.StoredFileName);
        AddReadOnlyRow(root, "MIME-Type", details.MimeType);
        AddReadOnlyRow(root, "Größe", FormatFileSize(details.FileSize));
        AddReadOnlyRow(root, "SHA-256", details.Sha256Hash);
        AddReadOnlyRow(root, "Archivpfad", details.RelativeStoragePath);
        AddReadOnlyRow(root, "Importiert", details.ImportedAtUtc.LocalDateTime.ToString("g"));
        AddReadOnlyRow(root, "Datei unveränderlich", details.IsImmutable ? "Ja" : "Nein");

        _documentTypeComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _documentTypeComboBox.Items.AddRange(DocumentTypeOption.All.Cast<object>().ToArray());
        _documentTypeComboBox.SelectedItem = DocumentTypeOption.All.Single(option => option.Value == details.DocumentType);
        AddEditableRow(root, "Dokumenttyp", _documentTypeComboBox);

        _documentDatePicker.Format = DateTimePickerFormat.Short;
        _documentDatePicker.ShowCheckBox = true;
        if (details.DocumentDate is DateOnly date)
        {
            _documentDatePicker.Value = date.ToDateTime(TimeOnly.MinValue);
            _documentDatePicker.Checked = true;
        }
        else
        {
            _documentDatePicker.Checked = false;
        }
        AddEditableRow(root, "Dokumentdatum", _documentDatePicker);

        _sourceTextBox.Text = details.Source ?? string.Empty;
        AddEditableRow(root, "Quelle", _sourceTextBox);

        _notesTextBox.Text = details.Notes ?? string.Empty;
        _notesTextBox.Multiline = true;
        _notesTextBox.ScrollBars = ScrollBars.Vertical;
        _notesTextBox.Height = 90;
        AddEditableRow(root, "Notizen", _notesTextBox);

        var linksText = details.Links.Count == 0
            ? "(keine Verknüpfungen)"
            : string.Join(Environment.NewLine, details.Links.Select(link => $"{DisplayTargetType(link.TargetType)}: {link.TargetDisplayName}"));
        var linksBox = new TextBox
        {
            ReadOnly = true,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Text = linksText,
            Height = 80,
        };
        AddEditableRow(root, "Verknüpfungen", linksBox);

        var buttons = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
        };
        var saveButton = new Button { Text = "Metadaten speichern", AutoSize = true, DialogResult = DialogResult.OK };
        var cancelButton = new Button { Text = "Schließen", AutoSize = true, DialogResult = DialogResult.Cancel };
        buttons.Controls.Add(saveButton);
        buttons.Controls.Add(cancelButton);
        AddEditableRow(root, string.Empty, buttons);

        AcceptButton = saveButton;
        CancelButton = cancelButton;
        Controls.Add(root);
    }

    private static void AddReadOnlyRow(TableLayoutPanel panel, string caption, string value)
    {
        var label = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(500, 0),
            Text = value,
        };
        AddEditableRow(panel, caption, label);
    }

    private static void AddEditableRow(TableLayoutPanel panel, string caption, Control control)
    {
        var row = panel.RowCount++;
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(new Label
        {
            AutoSize = true,
            Text = caption,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 7, 8, 7),
        }, 0, row);
        control.Dock = DockStyle.Top;
        control.Margin = new Padding(0, 3, 0, 6);
        panel.Controls.Add(control, 1, row);
    }

    private static string FormatFileSize(long bytes)
    {
        if (bytes >= 1024L * 1024L)
        {
            return $"{bytes / (1024D * 1024D):N2} MB ({bytes:N0} Bytes)";
        }

        if (bytes >= 1024L)
        {
            return $"{bytes / 1024D:N2} KB ({bytes:N0} Bytes)";
        }

        return $"{bytes:N0} Bytes";
    }

    private static string DisplayTargetType(DocumentLinkTargetType targetType)
        => targetType switch
        {
            DocumentLinkTargetType.Supplier => "Lieferant",
            DocumentLinkTargetType.Contract => "Vertrag",
            DocumentLinkTargetType.Invoice => "Rechnung",
            DocumentLinkTargetType.PurchaseOrder => "Bestellung",
            DocumentLinkTargetType.BankTransaction => "Banktransaktion",
            DocumentLinkTargetType.BankStatement => "Kontoauszug",
            DocumentLinkTargetType.Asset => "Asset",
            DocumentLinkTargetType.Project => "Projekt",
            DocumentLinkTargetType.CostCenter => "Kostenstelle",
            _ => targetType.ToString(),
        };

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
}
