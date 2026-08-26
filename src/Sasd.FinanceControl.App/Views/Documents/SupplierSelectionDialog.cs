using Sasd.FinanceControl.Application.Suppliers;

namespace Sasd.FinanceControl.App.Views.Documents;

/// <summary>Selects one active supplier for an append-only document link.</summary>
public sealed class SupplierSelectionDialog : Form
{
    private readonly ComboBox _supplierComboBox = new();

    /// <summary>Initializes the supplier selector.</summary>
    public SupplierSelectionDialog(IReadOnlyList<SupplierListItem> suppliers)
    {
        Text = "Lieferant verknüpfen";
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(520, 135);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(14),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        root.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Aktiven Lieferanten auswählen:",
            Margin = new Padding(0, 0, 0, 6),
        });

        _supplierComboBox.Dock = DockStyle.Top;
        _supplierComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        foreach (var supplier in suppliers.OrderBy(item => item.SupplierName, StringComparer.CurrentCultureIgnoreCase))
        {
            _supplierComboBox.Items.Add(new SupplierOption(
                supplier.Id,
                $"{supplier.SupplierNumber} – {supplier.SupplierName}"));
        }
        if (_supplierComboBox.Items.Count > 0)
        {
            _supplierComboBox.SelectedIndex = 0;
        }
        root.Controls.Add(_supplierComboBox);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
        };
        var okButton = new Button
        {
            Text = "Verknüpfen",
            AutoSize = true,
            DialogResult = DialogResult.OK,
            Enabled = suppliers.Count > 0,
        };
        var cancelButton = new Button { Text = "Abbrechen", AutoSize = true, DialogResult = DialogResult.Cancel };
        buttons.Controls.Add(okButton);
        buttons.Controls.Add(cancelButton);
        root.Controls.Add(buttons);

        AcceptButton = okButton;
        CancelButton = cancelButton;
        Controls.Add(root);
    }

    /// <summary>Gets the selected supplier identifier.</summary>
    public Guid SelectedSupplierId
        => (_supplierComboBox.SelectedItem as SupplierOption)?.Id
           ?? throw new InvalidOperationException("No supplier is selected.");

    private sealed record SupplierOption(Guid Id, string Label)
    {
        public override string ToString() => Label;
    }
}
