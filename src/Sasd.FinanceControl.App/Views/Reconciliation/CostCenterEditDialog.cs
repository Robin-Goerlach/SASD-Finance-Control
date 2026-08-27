using Sasd.FinanceControl.Application.Reconciliation;

namespace Sasd.FinanceControl.App.Views.Reconciliation;

/// <summary>Simple cost-centre master-data editor.</summary>
internal sealed class CostCenterEditDialog : Form
{
    private readonly TextBox _code = new() { Width = 180 };
    private readonly TextBox _name = new() { Width = 360 };
    private readonly TextBox _description = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Width = 360, Height = 90 };

    public CostCenterEditDialog(CostCenterListItem? existing = null)
    {
        Text = existing is null ? "Kostenstelle anlegen" : "Kostenstelle bearbeiten";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 310);
        AutoScaleMode = AutoScaleMode.Dpi;
        if (existing is not null)
        {
            _code.Text = existing.Code;
            _code.ReadOnly = true;
            _name.Text = existing.Name;
            _description.Text = existing.Description ?? string.Empty;
        }
        BuildUi();
    }

    public string Code => _code.Text.Trim().ToUpperInvariant();
    public string CostCenterName => _name.Text.Trim();
    public string? Description => string.IsNullOrWhiteSpace(_description.Text) ? null : _description.Text.Trim();

    private void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(12) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        Add(root, 0, "Kennung:", _code);
        Add(root, 1, "Name:", _name);
        Add(root, 2, "Beschreibung:", _description);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, AutoSize = true };
        var ok = new Button { Text = "Speichern", AutoSize = true };
        ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_code.Text) || string.IsNullOrWhiteSpace(_name.Text)) { MessageBox.Show(this, "Kennung und Name sind erforderlich.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            DialogResult = DialogResult.OK; Close();
        };
        buttons.Controls.Add(cancel); buttons.Controls.Add(ok);
        root.Controls.Add(buttons, 0, 3); root.SetColumnSpan(buttons, 2);
        AcceptButton = ok; CancelButton = cancel; Controls.Add(root);
    }

    private static void Add(TableLayoutPanel root, int row, string label, Control control)
    {
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(0, 7, 4, 0) }, 0, row);
        root.Controls.Add(control, 1, row);
    }
}
