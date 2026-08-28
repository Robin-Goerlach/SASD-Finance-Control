using System.Globalization;
using Sasd.FinanceControl.Application.Banking;

namespace Sasd.FinanceControl.App.Views.Banking;

/// <summary>
/// Collects one manually entered bank statement before it is finalized into
/// immutable Banking data.
/// </summary>
public sealed class ManualBankStatementDialog : Form
{
    private readonly Guid _bankAccountId;
    private readonly string _currencyCode;
    private readonly TextBox _statementNumber = new() { Width = 180 };
    private readonly DateTimePicker _periodFrom = new() { Format = DateTimePickerFormat.Short, Width = 115 };
    private readonly DateTimePicker _periodTo = new() { Format = DateTimePickerFormat.Short, Width = 115 };
    private readonly TextBox _openingBalance = new() { Width = 110 };
    private readonly TextBox _closingBalance = new() { Width = 110 };
    private readonly DataGridView _grid = new();
    private readonly Label _totalsLabel = new() { AutoSize = true, Padding = new Padding(8, 7, 8, 0) };

    /// <summary>Initializes the manual statement editor.</summary>
    public ManualBankStatementDialog(
        Guid bankAccountId,
        string accountDisplayName,
        string currencyCode)
    {
        _bankAccountId = bankAccountId;
        _currencyCode = currencyCode;
        Text = $"Kontoauszug manuell erfassen – {accountDisplayName}";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(1100, 650);
        Size = new Size(1300, 760);
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildUi(accountDisplayName);
    }

    /// <summary>Gets the validated request after the dialog returned OK.</summary>
    public ManualBankStatementRequest? Request { get; private set; }

    private void BuildUi(string accountDisplayName)
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(12),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(1200, 0),
            Text = $"Bankkonto: {accountDisplayName}. Die Daten bleiben bis zum Klick auf „Abschließen“ nur in diesem Dialog. Danach werden sie wie importierte Bankdaten unveränderlich gespeichert und zusätzlich als erzeugte CSV-Nachweisdatei archiviert.",
            Margin = new Padding(0, 0, 0, 10),
        }, 0, 0);

        var header = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0, 0, 0, 10),
        };
        var today = DateTime.Today;
        _periodFrom.Value = new DateTime(today.Year, today.Month, 1);
        _periodTo.Value = today;
        AddHeaderField(header, "Auszugsnr.", _statementNumber);
        AddHeaderField(header, "Von", _periodFrom);
        AddHeaderField(header, "Bis", _periodTo);
        AddHeaderField(header, $"Anfangssaldo ({_currencyCode})", _openingBalance);
        AddHeaderField(header, $"Endsaldo ({_currencyCode})", _closingBalance);
        root.Controls.Add(header, 0, 1);

        ConfigureGrid();
        root.Controls.Add(_grid, 0, 2);
        root.Controls.Add(_totalsLabel, 0, 3);

        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2,
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var rowButtons = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        var addButton = new Button { Text = "Buchung hinzufügen", AutoSize = true };
        addButton.Click += (_, _) => AddDefaultRow();
        var removeButton = new Button { Text = "Buchung entfernen", AutoSize = true };
        removeButton.Click += (_, _) => RemoveSelectedRow();
        rowButtons.Controls.AddRange([addButton, removeButton]);
        footer.Controls.Add(rowButtons, 0, 0);

        var dialogButtons = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
        };
        var cancelButton = new Button { Text = "Abbrechen", AutoSize = true, DialogResult = DialogResult.Cancel };
        var finishButton = new Button { Text = "Abschließen", AutoSize = true };
        finishButton.Click += (_, _) => Complete();
        dialogButtons.Controls.AddRange([cancelButton, finishButton]);
        footer.Controls.Add(dialogButtons, 1, 0);
        root.Controls.Add(footer, 0, 4);

        CancelButton = cancelButton;
        Controls.Add(root);
        _openingBalance.TextChanged += (_, _) => UpdateTotals();
        _closingBalance.TextChanged += (_, _) => UpdateTotals();
        _periodFrom.ValueChanged += (_, _) => UpdateTotals();
        _periodTo.ValueChanged += (_, _) => UpdateTotals();
        AddDefaultRow();
    }

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AutoGenerateColumns = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        _grid.EditMode = DataGridViewEditMode.EditOnEnter;
        _grid.CellValueChanged += (_, _) => UpdateTotals();
        _grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_grid.IsCurrentCellDirty)
            {
                _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        };

        _grid.Columns.Add(TextColumn("Buchungstag*", 95));
        _grid.Columns.Add(TextColumn("Wertstellung", 95));
        _grid.Columns.Add(TextColumn($"Betrag* ({_currencyCode})", 105));
        _grid.Columns.Add(new DataGridViewComboBoxColumn
        {
            HeaderText = "Soll/Haben*",
            Width = 95,
            FlatStyle = FlatStyle.Flat,
            Items = { "Soll", "Haben" },
        });
        _grid.Columns.Add(TextColumn("Zahlungspartner", 180));
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Verwendungs-/Originaltext*",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            MinimumWidth = 260,
        });
        _grid.Columns.Add(TextColumn("Gegenkonto IBAN", 150));
        _grid.Columns.Add(TextColumn("Mandatsreferenz", 140));
        _grid.Columns.Add(TextColumn("End-to-End-ID", 140));
        _grid.Columns.Add(TextColumn("Bankreferenz", 140));
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Storno", Width = 55 });
    }

    private static DataGridViewTextBoxColumn TextColumn(string header, int width)
        => new() { HeaderText = header, Width = width };

    private void AddDefaultRow()
    {
        var index = _grid.Rows.Add();
        var row = _grid.Rows[index];
        var defaultDate = DateTime.Today < _periodFrom.Value.Date
            ? _periodFrom.Value.Date
            : DateTime.Today > _periodTo.Value.Date ? _periodTo.Value.Date : DateTime.Today;
        row.Cells[0].Value = defaultDate.ToString("dd.MM.yyyy", CultureInfo.CurrentCulture);
        row.Cells[3].Value = "Soll";
        _grid.CurrentCell = row.Cells[0];
        _grid.BeginEdit(selectAll: true);
        UpdateTotals();
    }

    private void RemoveSelectedRow()
    {
        if (_grid.SelectedRows.Count == 1 && !_grid.SelectedRows[0].IsNewRow)
        {
            var row = _grid.SelectedRows[0];
            var hasMeaningfulData = row.Cells.Cast<DataGridViewCell>()
                .Where((_, index) => index is not 0 and not 3 and not 10)
                .Any(cell => !string.IsNullOrWhiteSpace(Convert.ToString(cell.Value, CultureInfo.CurrentCulture)))
                || row.Cells[10].Value is true;
            if (hasMeaningfulData && MessageBox.Show(
                    this,
                    $"Buchung in Zeile {row.Index + 1} wirklich entfernen?",
                    "Manueller Kontoauszug",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            _grid.Rows.Remove(row);
            UpdateTotals();
        }
    }

    private void Complete()
    {
        try
        {
            if (!_grid.EndEdit())
            {
                throw new ArgumentException("Die aktuelle Zelle enthält einen ungültigen Wert.");
            }

            var periodFrom = DateOnly.FromDateTime(_periodFrom.Value.Date);
            var periodTo = DateOnly.FromDateTime(_periodTo.Value.Date);
            if (periodFrom > periodTo)
            {
                throw new ArgumentException("Der Zeitraum beginnt nach seinem Ende.");
            }

            var transactions = new List<ManualBankTransactionRequest>(_grid.Rows.Count);
            foreach (DataGridViewRow row in _grid.Rows)
            {
                transactions.Add(ReadTransaction(row));
            }
            if (transactions.Count == 0)
            {
                throw new ArgumentException("Bitte mindestens eine Buchung erfassen.");
            }

            Request = new ManualBankStatementRequest(
                _bankAccountId,
                NullIfWhiteSpace(_statementNumber.Text),
                periodFrom,
                periodTo,
                ParseOptionalDecimal(_openingBalance.Text, "Anfangssaldo"),
                ParseOptionalDecimal(_closingBalance.Text, "Endsaldo"),
                transactions);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (ArgumentException exception)
        {
            MessageBox.Show(this, exception.Message, "Manueller Kontoauszug", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            if (exception is RowValidationException rowException
                && rowException.RowIndex >= 0
                && rowException.RowIndex < _grid.Rows.Count)
            {
                _grid.CurrentCell = _grid.Rows[rowException.RowIndex].Cells[rowException.ColumnIndex];
                _grid.BeginEdit(selectAll: true);
            }
        }
    }

    private static ManualBankTransactionRequest ReadTransaction(DataGridViewRow row)
    {
        DateOnly bookingDate;
        DateOnly? valueDate;
        try
        {
            bookingDate = ParseRequiredDate(Cell(row, 0), "Buchungstag");
        }
        catch (ArgumentException exception)
        {
            throw new RowValidationException(row.Index, 0, $"Zeile {row.Index + 1}: {exception.Message}");
        }
        try
        {
            valueDate = ParseOptionalDate(Cell(row, 1), "Wertstellung");
        }
        catch (ArgumentException exception)
        {
            throw new RowValidationException(row.Index, 1, $"Zeile {row.Index + 1}: {exception.Message}");
        }
        var amountText = Cell(row, 2);
        if (!TryParseDecimal(amountText, out var amount) || amount == 0m)
        {
            throw new RowValidationException(row.Index, 2, $"Zeile {row.Index + 1}: Der Betrag ist ungültig oder 0,00.");
        }

        var directionText = Cell(row, 3);
        var direction = directionText switch
        {
            "Soll" => "debit",
            "Haben" => "credit",
            _ => throw new RowValidationException(row.Index, 3, $"Zeile {row.Index + 1}: Bitte Soll oder Haben auswählen."),
        };
        var description = Cell(row, 5).Trim();
        if (description.Length == 0)
        {
            throw new RowValidationException(row.Index, 5, $"Zeile {row.Index + 1}: Ein Verwendungs-/Originaltext ist erforderlich.");
        }

        // Direction and magnitude stay separate in transient UI state. The
        // Application boundary is the single place that assigns the sign.
        amount = Math.Abs(amount);
        return new ManualBankTransactionRequest(
            bookingDate,
            valueDate,
            amount,
            direction,
            description,
            NullIfWhiteSpace(Cell(row, 4)),
            NullIfWhiteSpace(Cell(row, 6)),
            NullIfWhiteSpace(Cell(row, 7)),
            NullIfWhiteSpace(Cell(row, 8)),
            NullIfWhiteSpace(Cell(row, 9)),
            row.Cells[10].Value is bool reversal && reversal);
    }

    private static string Cell(DataGridViewRow row, int index)
        => Convert.ToString(row.Cells[index].Value, CultureInfo.CurrentCulture) ?? string.Empty;

    private static DateOnly ParseRequiredDate(string value, string field)
        => ParseOptionalDate(value, field)
           ?? throw new ArgumentException($"{field} ist erforderlich und muss ein gültiges Datum sein.");

    private static DateOnly? ParseOptionalDate(string value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        if (DateTime.TryParse(value.Trim(), CultureInfo.CurrentCulture, DateTimeStyles.None, out var current)
            || DateTime.TryParse(value.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out current))
        {
            return DateOnly.FromDateTime(current.Date);
        }

        throw new ArgumentException($"{field} ist kein gültiges Datum.");
    }

    private static decimal? ParseOptionalDecimal(string value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        if (!TryParseDecimal(value, out var amount))
        {
            throw new ArgumentException($"{field} ist keine gültige Zahl.");
        }
        return amount;
    }

    private static bool TryParseDecimal(string value, out decimal amount)
        => decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out amount)
           || decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out amount);

    private static string? NullIfWhiteSpace(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void AddHeaderField(FlowLayoutPanel panel, string caption, Control control)
    {
        panel.Controls.Add(new Label
        {
            Text = caption + ":",
            AutoSize = true,
            Margin = new Padding(8, 7, 3, 0),
        });
        panel.Controls.Add(control);
    }

    private void UpdateTotals()
    {
        decimal debit = 0m;
        decimal credit = 0m;
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (!TryParseDecimal(Cell(row, 2), out var magnitude) || magnitude == 0m)
            {
                continue;
            }

            if (Cell(row, 3) == "Soll")
            {
                debit += Math.Abs(magnitude);
            }
            else if (Cell(row, 3) == "Haben")
            {
                credit += Math.Abs(magnitude);
            }
        }

        var movement = credit - debit;
        var text = $"Soll: {debit:N2} {_currencyCode}   Haben: {credit:N2} {_currencyCode}   Veränderung: {movement:N2} {_currencyCode}";
        _totalsLabel.ForeColor = SystemColors.ControlText;
        if (ParseOptionalDecimalForTotals(_openingBalance.Text) is decimal opening)
        {
            var expected = decimal.Round(opening + movement, 2, MidpointRounding.AwayFromZero);
            text += $"   Erwarteter Endsaldo: {expected:N2} {_currencyCode}";
            if (ParseOptionalDecimalForTotals(_closingBalance.Text) is decimal closing)
            {
                var matches = expected == decimal.Round(closing, 2, MidpointRounding.AwayFromZero);
                text += matches ? "   ✓ Salden stimmen überein" : "   ⚠ Endsaldo stimmt nicht überein";
                _totalsLabel.ForeColor = matches ? Color.DarkGreen : Color.DarkRed;
            }
        }

        _totalsLabel.Text = text;
    }

    private static decimal? ParseOptionalDecimalForTotals(string value)
        => TryParseDecimal(value, out var amount) ? amount : null;

    private sealed class RowValidationException(int rowIndex, int columnIndex, string message)
        : ArgumentException(message)
    {
        public int RowIndex { get; } = rowIndex;
        public int ColumnIndex { get; } = columnIndex;
    }
}
