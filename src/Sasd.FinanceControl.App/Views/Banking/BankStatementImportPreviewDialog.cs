using Sasd.FinanceControl.Application.Banking;

namespace Sasd.FinanceControl.App.Views.Banking;

/// <summary>
/// Read-only confirmation dialog shown before immutable banking data is committed.
/// </summary>
public sealed class BankStatementImportPreviewDialog : Form
{
    /// <summary>Initializes the preview dialog.</summary>
    public BankStatementImportPreviewDialog(BankStatementImportPreview preview)
    {
        ArgumentNullException.ThrowIfNull(preview);
        Text = "Kontoauszug prüfen und importieren";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(900, 560);
        Size = new Size(1100, 700);
        AutoScaleMode = AutoScaleMode.Dpi;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(12),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var duplicateText = preview.StatementAlreadyImported
            ? "ACHTUNG: Diese Quelldatei wurde für das ausgewählte Konto bereits importiert. Ein erneuter Commit erzeugt keine zweite Buchung."
            : "Die Quelldatei wurde für dieses Konto noch nicht importiert.";
        root.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(1040, 0),
            Text = duplicateText,
            Font = new Font(SystemFonts.MessageBoxFont ?? Control.DefaultFont, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 8),
        }, 0, 0);

        var summary = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(1040, 0),
            Text =
                $"Konto: {preview.BankAccountDisplayName}   |   Datei: {preview.SourceFileName}\r\n" +
                $"Zeitraum: {FormatDate(preview.PeriodFrom)} – {FormatDate(preview.PeriodTo)}   |   " +
                $"Auszugsnr.: {preview.StatementNumber ?? "–"}   |   Transaktionen: {preview.TransactionCount}   |   bereits bekannte Umsätze: {preview.ExistingTransactionCount}\r\n" +
                $"Soll gesamt: {preview.DebitTotal:N2} {preview.CurrencyCode}   |   Haben gesamt: {preview.CreditTotal:N2} {preview.CurrencyCode}\r\n" +
                $"CSV: {preview.EncodingName}, {preview.DelimiterDescription}   |   SHA-256: {preview.FileSha256}",
            Margin = new Padding(0, 0, 0, 10),
        };
        root.Controls.Add(summary, 0, 1);

        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoGenerateColumns = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        };
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zeile", DataPropertyName = nameof(PreviewRow.Row), Width = 55 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Buchung", DataPropertyName = nameof(PreviewRow.BookingDate), Width = 90 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Valuta", DataPropertyName = nameof(PreviewRow.ValueDate), Width = 90 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Betrag", DataPropertyName = nameof(PreviewRow.Amount), Width = 105, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Richtung", DataPropertyName = nameof(PreviewRow.Direction), Width = 80 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zahlungspartner", DataPropertyName = nameof(PreviewRow.Counterparty), Width = 180 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Originaltext", DataPropertyName = nameof(PreviewRow.Description), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 260 });
        grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Bekannt", DataPropertyName = nameof(PreviewRow.Existing), Width = 60 });
        grid.DataSource = preview.Rows.Select(row => new PreviewRow(
            row.SourceRowNumber,
            row.BookingDate.ToString("dd.MM.yyyy"),
            row.ValueDate?.ToString("dd.MM.yyyy") ?? string.Empty,
            $"{row.Amount:N2} {row.CurrencyCode}",
            row.Direction == "debit" ? "Soll" : "Haben",
            row.CounterpartyName ?? string.Empty,
            row.RawDescription,
            row.WillReuseExistingTransaction)).ToList();
        root.Controls.Add(grid, 0, 2);

        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2 };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var warningText = preview.Warnings.Count == 0
            ? "Keine Parser-Warnungen. Der Import bleibt nach dem Commit unveränderlich."
            : "Hinweise: " + string.Join("  •  ", preview.Warnings);
        bottom.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(760, 0),
            Text = warningText,
            Margin = new Padding(0, 8, 12, 0),
        }, 0, 0);
        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 8, 0, 0) };
        var cancel = new Button { Text = "Abbrechen", AutoSize = true, DialogResult = DialogResult.Cancel };
        var import = new Button { Text = preview.StatementAlreadyImported ? "Bereits importiert – schließen" : "Unveränderlich importieren", AutoSize = true, DialogResult = preview.StatementAlreadyImported ? DialogResult.Cancel : DialogResult.OK };
        buttons.Controls.AddRange([cancel, import]);
        bottom.Controls.Add(buttons, 1, 0);
        root.Controls.Add(bottom, 0, 3);

        Controls.Add(root);
        AcceptButton = preview.StatementAlreadyImported ? null : import;
        CancelButton = cancel;
    }

    private static string FormatDate(DateOnly? value) => value?.ToString("dd.MM.yyyy") ?? "?";

    private sealed record PreviewRow(int Row, string BookingDate, string ValueDate, string Amount, string Direction, string Counterparty, string Description, bool Existing);
}
