using Sasd.FinanceControl.Application.Reconciliation;

namespace Sasd.FinanceControl.App.Views.Reconciliation;

/// <summary>Collects project/cost-centre dimensions for one invoice-line allocation.</summary>
internal sealed class CostAllocationDialog : Form
{
    private readonly ComboBox _project = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 360 };
    private readonly ComboBox _costCenter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 360 };
    private readonly NumericUpDown _amount = new() { DecimalPlaces = 2, ThousandsSeparator = true, Width = 140 };
    private readonly TextBox _note = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Width = 420, Height = 70 };
    private readonly decimal _remaining;

    public CostAllocationDialog(
        IReadOnlyList<ProjectListItem> projects,
        IReadOnlyList<CostCenterListItem> costCenters,
        decimal remainingNetAmount,
        string currencyCode)
    {
        _remaining = remainingNetAmount;
        Text = "Kosten zuordnen";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(620, 360);
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildUi(projects, costCenters, currencyCode);
    }

    public Guid? ProjectId => (_project.SelectedItem as ProjectOption)?.Id;
    public Guid? CostCenterId => (_costCenter.SelectedItem as CostCenterOption)?.Id;
    public decimal NetAmount => decimal.Round(_amount.Value, 2, MidpointRounding.AwayFromZero);
    public string? Note => string.IsNullOrWhiteSpace(_note.Text) ? null : _note.Text.Trim();

    private void BuildUi(IReadOnlyList<ProjectListItem> projects, IReadOnlyList<CostCenterListItem> costCenters, string currencyCode)
    {
        _project.Items.Add(new ProjectOption(null, "– kein Projekt –"));
        foreach (var item in projects.Where(item => item.IsActive)) _project.Items.Add(new ProjectOption(item.Id, $"{item.ProjectNumber} – {item.Name}"));
        _project.SelectedIndex = 0;

        _costCenter.Items.Add(new CostCenterOption(null, "– keine Kostenstelle –"));
        foreach (var item in costCenters.Where(item => item.IsActive)) _costCenter.Items.Add(new CostCenterOption(item.Id, $"{item.Code} – {item.Name}"));
        _costCenter.SelectedIndex = 0;

        var max = Math.Max(0.01m, Math.Abs(_remaining));
        _amount.Minimum = _remaining < 0m ? -max : 0.01m;
        _amount.Maximum = _remaining < 0m ? -0.01m : max;
        _amount.Value = _remaining;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, Padding = new Padding(12) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        AddRow(root, 0, "Projekt:", _project);
        AddRow(root, 1, "Kostenstelle:", _costCenter);
        AddRow(root, 2, $"Netto-Betrag ({currencyCode}):", _amount);
        root.Controls.Add(new Label { Text = "Notiz:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) }, 0, 3);
        root.Controls.Add(_note, 1, 3);
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, AutoSize = true };
        var ok = new Button { Text = "Zuordnen", AutoSize = true };
        ok.Click += (_, _) => AcceptValue();
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        root.Controls.Add(buttons, 0, 5);
        root.SetColumnSpan(buttons, 2);
        AcceptButton = ok;
        CancelButton = cancel;
        Controls.Add(root);
    }

    private void AcceptValue()
    {
        if (ProjectId is null && CostCenterId is null)
        {
            MessageBox.Show(this, "Bitte mindestens ein Projekt oder eine Kostenstelle auswählen.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (_amount.Value == 0m || Math.Sign(_amount.Value) != Math.Sign(_remaining) || Math.Abs(_amount.Value) > Math.Abs(_remaining))
        {
            MessageBox.Show(this, "Der Betrag muss zum Vorzeichen und zum offenen Nettobetrag der Position passen.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }

    private static void AddRow(TableLayoutPanel root, int row, string label, Control control)
    {
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(0, 7, 4, 0) }, 0, row);
        root.Controls.Add(control, 1, row);
    }

    private sealed record ProjectOption(Guid? Id, string Text) { public override string ToString() => Text; }
    private sealed record CostCenterOption(Guid? Id, string Text) { public override string ToString() => Text; }
}
