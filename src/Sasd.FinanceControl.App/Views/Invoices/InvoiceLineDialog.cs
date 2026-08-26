using System.Globalization;
using Sasd.FinanceControl.Application.Invoices;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Invoices;

/// <summary>Small editor for one incoming-invoice line item.</summary>
public sealed class InvoiceLineDialog : Form
{
    private readonly Guid? _lineId;
    private readonly TextBox _description = new();
    private readonly TextBox _quantity = new() { Text = "1" };
    private readonly TextBox _unit = new() { Text = "Stück" };
    private readonly TextBox _unitPrice = new();
    private readonly TextBox _taxRate = new() { Text = "19" };
    private readonly Label _preview = new() { AutoSize = true };

    /// <summary>Initializes a new or existing line editor.</summary>
    public InvoiceLineDialog(InvoiceLineRequest? existing = null)
    {
        _lineId = existing?.Id;
        Text = existing is null ? "Rechnungsposition hinzufügen" : "Rechnungsposition bearbeiten";
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(560, 330);
        MinimumSize = new Size(520, 300);
        AutoScaleMode = AutoScaleMode.Dpi;

        BuildUi();
        if (existing is not null)
        {
            _description.Text = existing.Description;
            _quantity.Text = existing.Quantity.ToString("G29", CultureInfo.CurrentCulture);
            _unit.Text = existing.Unit ?? string.Empty;
            _unitPrice.Text = existing.UnitPriceNet.ToString("G29", CultureInfo.CurrentCulture);
            _taxRate.Text = existing.TaxRatePercent.ToString("G29", CultureInfo.CurrentCulture);
        }
        UpdatePreview();
    }

    /// <summary>Gets the validated line request after an OK result.</summary>
    public InvoiceLineRequest? Result { get; private set; }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            ColumnCount = 2,
            RowCount = 7,
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        _description.Multiline = true;
        _description.Height = 60;
        AddRow(root, 0, "Beschreibung*", _description);
        AddRow(root, 1, "Menge*", _quantity);
        AddRow(root, 2, "Einheit", _unit);
        AddRow(root, 3, "Einzelpreis netto*", _unitPrice);
        AddRow(root, 4, "USt. %*", _taxRate);
        AddRow(root, 5, "Vorschau", _preview);

        foreach (var box in new[] { _quantity, _unitPrice, _taxRate })
        {
            box.TextChanged += (_, _) => UpdatePreview();
        }

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
        };
        var save = new Button { Text = "Übernehmen", AutoSize = true };
        save.Click += (_, _) => Save();
        var cancel = new Button { Text = "Abbrechen", AutoSize = true, DialogResult = DialogResult.Cancel };
        buttons.Controls.AddRange([save, cancel]);
        root.Controls.Add(buttons, 0, 6);
        root.SetColumnSpan(buttons, 2);

        AcceptButton = save;
        CancelButton = cancel;
        Controls.Add(root);
    }

    private void Save()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_description.Text))
            {
                throw new ArgumentException("Bitte eine Positionsbeschreibung eingeben.");
            }
            var quantity = ParseRequiredDecimal(_quantity.Text, "Menge");
            var unitPrice = ParseRequiredDecimal(_unitPrice.Text, "Einzelpreis netto");
            var taxRate = ParseRequiredDecimal(_taxRate.Text, "USt.-Satz");

            // Let the domain aggregate perform the definitive finance-specific
            // validation and cent rounding before the request is accepted.
            var validationLine = _lineId is Guid id
                ? InvoiceLine.Revise(id, 1, _description.Text, quantity, NullIfWhiteSpace(_unit.Text), unitPrice, taxRate)
                : InvoiceLine.Create(1, _description.Text, quantity, NullIfWhiteSpace(_unit.Text), unitPrice, taxRate);

            Result = new InvoiceLineRequest(
                _lineId,
                validationLine.Description,
                validationLine.Quantity,
                validationLine.Unit,
                validationLine.UnitPriceNet,
                validationLine.TaxRatePercent);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (ArgumentException exception)
        {
            MessageBox.Show(this, exception.Message, "Rechnungsposition", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void UpdatePreview()
    {
        if (!TryParseDecimal(_quantity.Text, out var quantity)
            || !TryParseDecimal(_unitPrice.Text, out var unitPrice)
            || !TryParseDecimal(_taxRate.Text, out var taxRate))
        {
            _preview.Text = "–";
            return;
        }

        try
        {
            var line = InvoiceLine.Create(1, "Vorschau", quantity, null, unitPrice, taxRate);
            _preview.Text = $"Netto {line.NetAmount:N2}  |  Steuer {line.TaxAmount:N2}  |  Brutto {line.GrossAmount:N2}";
        }
        catch (ArgumentException)
        {
            _preview.Text = "–";
        }
    }

    private static void AddRow(TableLayoutPanel panel, int row, string caption, Control control)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(new Label
        {
            Text = caption,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 7, 8, 4),
        }, 0, row);
        control.Dock = DockStyle.Top;
        panel.Controls.Add(control, 1, row);
    }

    private static decimal ParseRequiredDecimal(string value, string field)
    {
        if (TryParseDecimal(value, out var result))
        {
            return result;
        }
        throw new ArgumentException($"{field} ist keine gültige Zahl.");
    }

    private static bool TryParseDecimal(string value, out decimal result)
        => decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out result)
           || decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out result);

    private static string? NullIfWhiteSpace(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
