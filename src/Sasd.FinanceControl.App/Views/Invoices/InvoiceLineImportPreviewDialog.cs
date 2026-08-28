using System.Globalization;
using Sasd.FinanceControl.Application.Invoices;

namespace Sasd.FinanceControl.App.Views.Invoices;

/// <summary>
/// Read-only preview shown before imported invoice lines are copied into the editor.
/// </summary>
public sealed class InvoiceLineImportPreviewDialog : Form
{
    private readonly InvoiceLineImportPreview _preview;
    private readonly DataGridView _grid = new();
    private readonly TextBox _issues = new();

    /// <summary>Initializes a preview dialog for one parsed CSV source.</summary>
    public InvoiceLineImportPreviewDialog(InvoiceLineImportPreview preview)
    {
        _preview = preview ?? throw new ArgumentNullException(nameof(preview));

        Text = "Rechnungspositionen – CSV-Vorschau";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1100, 720);
        MinimumSize = new Size(900, 600);
        AutoScaleMode = AutoScaleMode.Dpi;

        BuildUi();
        BindPreview();
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            ColumnCount = 1,
            RowCount = 5,
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 70F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 30F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(1040, 0),
            Text = $"{_preview.SourceFileName} | {_preview.Format} | {_preview.EncodingName} | "
                   + $"{_preview.DelimiterDescription} | SHA-256 {_preview.Sha256Hash}",
            Margin = new Padding(0, 0, 0, 8),
        }, 0, 0);

        ConfigureGrid();
        root.Controls.Add(_grid, 0, 1);

        root.Controls.Add(new Label
        {
            AutoSize = true,
            Text = $"Vorschau: {_preview.Rows.Count} Position(en) | "
                   + $"Netto {_preview.NetAmount:N2} | Steuer {_preview.TaxAmount:N2} | Brutto {_preview.GrossAmount:N2}",
            Margin = new Padding(0, 8, 0, 6),
        }, 0, 2);

        _issues.Dock = DockStyle.Fill;
        _issues.Multiline = true;
        _issues.ReadOnly = true;
        _issues.ScrollBars = ScrollBars.Both;
        _issues.WordWrap = false;
        root.Controls.Add(_issues, 0, 3);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            Margin = new Padding(0, 8, 0, 0),
        };
        var apply = new Button
        {
            Text = "Positionen übernehmen",
            AutoSize = true,
            DialogResult = DialogResult.OK,
            Enabled = _preview.CanImport,
        };
        var cancel = new Button
        {
            Text = "Abbrechen",
            AutoSize = true,
            DialogResult = DialogResult.Cancel,
        };
        buttons.Controls.AddRange([apply, cancel]);
        root.Controls.Add(buttons, 0, 4);

        AcceptButton = apply;
        CancelButton = cancel;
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
            HeaderText = "CSV-Zeile",
            DataPropertyName = nameof(PreviewRow.SourceRow),
            Width = 80,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Beschreibung",
            DataPropertyName = nameof(PreviewRow.Description),
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            MinimumWidth = 220,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Menge",
            DataPropertyName = nameof(PreviewRow.Quantity),
            Width = 85,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Einheit",
            DataPropertyName = nameof(PreviewRow.Unit),
            Width = 85,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Einzel netto",
            DataPropertyName = nameof(PreviewRow.UnitPriceNet),
            Width = 110,
            DefaultCellStyle = RightAligned(),
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "USt. %",
            DataPropertyName = nameof(PreviewRow.TaxRate),
            Width = 75,
            DefaultCellStyle = RightAligned(),
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Netto",
            DataPropertyName = nameof(PreviewRow.Net),
            Width = 105,
            DefaultCellStyle = RightAligned(),
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Steuer",
            DataPropertyName = nameof(PreviewRow.Tax),
            Width = 100,
            DefaultCellStyle = RightAligned(),
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Brutto",
            DataPropertyName = nameof(PreviewRow.Gross),
            Width = 105,
            DefaultCellStyle = RightAligned(),
        });
    }

    private void BindPreview()
    {
        _grid.DataSource = _preview.Rows
            .Select(row => new PreviewRow(
                row.SourceRowNumber,
                row.Line.Description,
                row.Line.Quantity.ToString("G29", CultureInfo.CurrentCulture),
                row.Line.Unit ?? string.Empty,
                row.Line.UnitPriceNet.ToString("N2", CultureInfo.CurrentCulture),
                row.Line.TaxRatePercent.ToString("G29", CultureInfo.CurrentCulture),
                row.NetAmount.ToString("N2", CultureInfo.CurrentCulture),
                row.TaxAmount.ToString("N2", CultureInfo.CurrentCulture),
                row.GrossAmount.ToString("N2", CultureInfo.CurrentCulture)))
            .ToList();

        _issues.Text = _preview.Issues.Count == 0
            ? "Keine Importfehler erkannt. Die Vorschau kann vollständig übernommen werden."
            : string.Join(
                Environment.NewLine,
                _preview.Issues.Select(issue => issue.SourceRowNumber is int row
                    ? $"CSV-Zeile {row}: {issue.Message}"
                    : issue.Message));
    }

    private static DataGridViewCellStyle RightAligned()
        => new() { Alignment = DataGridViewContentAlignment.MiddleRight };

    private sealed record PreviewRow(
        int SourceRow,
        string Description,
        string Quantity,
        string Unit,
        string UnitPriceNet,
        string TaxRate,
        string Net,
        string Tax,
        string Gross);
}
