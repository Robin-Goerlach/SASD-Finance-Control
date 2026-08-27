using Sasd.FinanceControl.Application.Reconciliation;

namespace Sasd.FinanceControl.App.Views.Reconciliation;

/// <summary>
/// Lets the user select an immutable bank transaction for invoice or contract reconciliation.
/// </summary>
internal sealed class BankTransactionSelectionDialog : Form
{
    private readonly DataGridView _grid = new();
    private readonly NumericUpDown _amount = new()
    {
        DecimalPlaces = 2,
        Minimum = 0.01m,
        Maximum = 1_000_000_000m,
        ThousandsSeparator = true,
        Width = 130,
    };
    private readonly TextBox _note = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Height = 60, Width = 520 };
    private readonly bool _requiresAmount;
    private readonly decimal _maximumAmount;

    /// <summary>Initializes the selection dialog.</summary>
    public BankTransactionSelectionDialog(
        IReadOnlyList<InvoicePaymentCandidate> candidates,
        decimal? maximumAmount,
        string title)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        _requiresAmount = maximumAmount is decimal;
        _maximumAmount = maximumAmount ?? 0m;
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(900, 520);
        MinimumSize = new Size(760, 420);
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildUi(candidates);
    }

    /// <summary>Gets the selected bank transaction.</summary>
    public InvoicePaymentCandidate? SelectedCandidate { get; private set; }

    /// <summary>Gets the requested allocation amount for invoice reconciliation.</summary>
    public decimal Amount => decimal.Round(_amount.Value, 2, MidpointRounding.AwayFromZero);

    /// <summary>Gets the optional business note.</summary>
    public string? Note => string.IsNullOrWhiteSpace(_note.Text) ? null : _note.Text.Trim();

    private void BuildUi(IReadOnlyList<InvoicePaymentCandidate> candidates)
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(12) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Wählen Sie eine unveränderliche Soll-Buchung aus. Bereits für Rechnungen verwendete Beträge werden bei 'Verfügbar' abgezogen.",
            MaximumSize = new Size(850, 0),
            Margin = new Padding(0, 0, 0, 8),
        }, 0, 0);

        ConfigureGrid();
        _grid.DataSource = candidates.Select(item => new CandidateRow(
            item,
            item.BookingDate.ToString("dd.MM.yyyy"),
            item.Counterparty,
            item.Description,
            $"{item.TransactionAmount:N2} {item.CurrencyCode}",
            $"{item.AvailableAmount:N2} {item.CurrencyCode}")).ToList();
        root.Controls.Add(_grid, 0, 1);

        var details = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 8, 0, 0) };
        if (_requiresAmount)
        {
            details.Controls.Add(new Label { Text = "Zuordnungsbetrag:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
            _amount.Maximum = Math.Max(0.01m, _maximumAmount);
            _amount.Value = Math.Min(_amount.Maximum, _maximumAmount);
            details.Controls.Add(_amount);
        }
        details.Controls.Add(new Label { Text = "Notiz:", AutoSize = true, Margin = new Padding(12, 7, 4, 0) });
        details.Controls.Add(_note);
        root.Controls.Add(details, 0, 2);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
        var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, AutoSize = true };
        var ok = new Button { Text = "Übernehmen", AutoSize = true };
        ok.Click += (_, _) => AcceptSelection();
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        root.Controls.Add(buttons, 0, 3);
        AcceptButton = ok;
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
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Datum", DataPropertyName = nameof(CandidateRow.Date), Width = 90 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zahlungspartner", DataPropertyName = nameof(CandidateRow.Counterparty), Width = 180 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Verwendungszweck", DataPropertyName = nameof(CandidateRow.Description), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 260 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Betrag", DataPropertyName = nameof(CandidateRow.Amount), Width = 120 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Verfügbar", DataPropertyName = nameof(CandidateRow.Available), Width = 120 });
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) AcceptSelection(); };
    }

    private void AcceptSelection()
    {
        if (_grid.CurrentRow?.DataBoundItem is not CandidateRow row)
        {
            MessageBox.Show(this, "Bitte zuerst eine Banktransaktion auswählen.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_requiresAmount)
        {
            var max = Math.Min(_maximumAmount, row.Candidate.AvailableAmount);
            if (_amount.Value <= 0m || _amount.Value > max)
            {
                MessageBox.Show(this, $"Der Betrag darf höchstens {max:N2} {row.Candidate.CurrencyCode} betragen.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }

        SelectedCandidate = row.Candidate;
        DialogResult = DialogResult.OK;
        Close();
    }

    private sealed record CandidateRow(
        InvoicePaymentCandidate Candidate,
        string Date,
        string Counterparty,
        string Description,
        string Amount,
        string Available);
}
