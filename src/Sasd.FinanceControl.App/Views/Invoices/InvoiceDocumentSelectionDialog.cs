using Sasd.FinanceControl.Application.Documents;

namespace Sasd.FinanceControl.App.Views.Invoices;

/// <summary>Selects an already archived document to link to an invoice.</summary>
public sealed class InvoiceDocumentSelectionDialog : Form
{
    private readonly DataGridView _grid = new();

    /// <summary>Initializes the dialog from archive search results.</summary>
    public InvoiceDocumentSelectionDialog(IReadOnlyList<DocumentListItem> documents)
    {
        ArgumentNullException.ThrowIfNull(documents);
        Text = "Rechnungsdokument verknüpfen";
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(920, 520);
        MinimumSize = new Size(760, 430);
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildUi();
        _grid.DataSource = documents.Select(item => new DocumentRow(
            item.Id,
            item.DocumentDate?.ToString("dd.MM.yyyy") ?? string.Empty,
            item.DocumentType.ToString(),
            item.OriginalFileName,
            item.Source ?? string.Empty,
            item.Sha256Hash[..Math.Min(12, item.Sha256Hash.Length)] + "…")).ToList();
    }

    /// <summary>Gets the selected archive document id.</summary>
    public Guid? SelectedDocumentId
        => _grid.CurrentRow?.DataBoundItem is DocumentRow row ? row.Id : null;

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            ColumnCount = 1,
            RowCount = 2,
        };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoGenerateColumns = false;
        _grid.RowHeadersVisible = false;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Datum", DataPropertyName = nameof(DocumentRow.Date), Width = 90 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Typ", DataPropertyName = nameof(DocumentRow.Type), Width = 110 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Datei", DataPropertyName = nameof(DocumentRow.FileName), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 260 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Quelle", DataPropertyName = nameof(DocumentRow.Source), Width = 160 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "SHA-256", DataPropertyName = nameof(DocumentRow.Hash), Width = 130 });
        root.Controls.Add(_grid, 0, 0);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 10, 0, 0),
        };
        var ok = new Button { Text = "Verknüpfen", AutoSize = true, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Abbrechen", AutoSize = true, DialogResult = DialogResult.Cancel };
        buttons.Controls.AddRange([ok, cancel]);
        root.Controls.Add(buttons, 0, 1);
        AcceptButton = ok;
        CancelButton = cancel;
        Controls.Add(root);
    }

    private sealed record DocumentRow(Guid Id, string Date, string Type, string FileName, string Source, string Hash);
}
