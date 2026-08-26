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
            RowCount = 4,
            Padding = new Padding(12),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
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
        root.Controls.Add(footer, 0, 3);

        CancelButton = cancelButton;
        Controls.Add(root);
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
        row.Cells[0].Value = DateTime.Today.ToString("dd.MM.yyyy", CultureInfo.CurrentCulture);
        row.Cells[3].Value = "Soll";
        _grid.CurrentCell = row.Cells[0];
    }

    private void RemoveSelectedRow()
    {
        if (_grid.SelectedRows.Count == 1 && !_grid.SelectedRows[0].IsNewRow)
        {
            _grid.Rows.Remove(_grid.SelectedRows[0]);
        }
    }

    private void Complete()
    {
        try
        {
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
        }
    }

    private static ManualBankTransactionRequest ReadTransaction(DataGridViewRow row)
    {
        var bookingDate = ParseRequiredDate(Cell(row, 0), "Buchungstag");
        var valueDate = ParseOptionalDate(Cell(row, 1), "Wertstellung");
        var amountText = Cell(row, 2);
        if (!TryParseDecimal(amountText, out var amount) || amount == 0m)
        {
            throw new ArgumentException($"Zeile {row.Index + 1}: Der Betrag ist ungültig oder 0,00.");
        }

        var directionText = Cell(row, 3);
        var direction = directionText switch
        {
            "Soll" => "debit",
            "Haben" => "credit",
            _ => throw new ArgumentException($"Zeile {row.Index + 1}: Bitte Soll oder Haben auswählen."),
        };
        var description = Cell(row, 5).Trim();
        if (description.Length == 0)
        {
            throw new ArgumentException($"Zeile {row.Index + 1}: Ein Verwendungs-/Originaltext ist erforderlich.");
        }

        // The application service normalizes the sign once more. Doing it here
        // makes the request self-explanatory when inspected in a debugger.
        amount = direction == "debit" ? -Math.Abs(amount) : Math.Abs(amount);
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
}
