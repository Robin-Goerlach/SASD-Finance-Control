namespace Sasd.FinanceControl.App.Views.Reconciliation;

/// <summary>Captures the mandatory reason for voiding an allocation or match.</summary>
internal sealed class VoidReasonDialog : Form
{
    private readonly TextBox _reason = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };

    public VoidReasonDialog(string title)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(520, 220);
        MinimumSize = new Size(420, 190);
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildUi();
    }

    public string Reason => _reason.Text.Trim();

    private void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(12) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.Controls.Add(new Label { Text = "Grund der Korrektur (wird historisch gespeichert):", AutoSize = true, Margin = new Padding(0, 0, 0, 6) }, 0, 0);
        root.Controls.Add(_reason, 0, 1);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
        var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, AutoSize = true };
        var ok = new Button { Text = "Stornieren", AutoSize = true };
        ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_reason.Text))
            {
                MessageBox.Show(this, "Bitte einen Grund eingeben.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        root.Controls.Add(buttons, 0, 2);
        AcceptButton = ok;
        CancelButton = cancel;
        Controls.Add(root);
    }
}
