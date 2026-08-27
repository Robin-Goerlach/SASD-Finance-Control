using Sasd.FinanceControl.Application.Reconciliation;

namespace Sasd.FinanceControl.App.Views.Reconciliation;

/// <summary>Simple project master-data editor used by the Milestone 8 reconciliation workspace.</summary>
internal sealed class ProjectEditDialog : Form
{
    private readonly TextBox _name = new() { Width = 360 };
    private readonly TextBox _description = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Width = 360, Height = 90 };
    private readonly DateTimePicker _start = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true };
    private readonly DateTimePicker _end = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true };

    public ProjectEditDialog(ProjectListItem? existing = null)
    {
        Text = existing is null ? "Projekt anlegen" : "Projekt bearbeiten";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 340);
        AutoScaleMode = AutoScaleMode.Dpi;
        if (existing is not null)
        {
            _name.Text = existing.Name;
            _description.Text = existing.Description ?? string.Empty;
            SetDate(_start, existing.StartDate);
            SetDate(_end, existing.EndDate);
        }
        BuildUi();
    }

    public string ProjectName => _name.Text.Trim();
    public string? Description => string.IsNullOrWhiteSpace(_description.Text) ? null : _description.Text.Trim();
    public DateOnly? StartDate => ReadDate(_start);
    public DateOnly? EndDate => ReadDate(_end);

    private void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(12) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        Add(root, 0, "Name:", _name);
        Add(root, 1, "Start:", _start);
        Add(root, 2, "Ende:", _end);
        Add(root, 3, "Beschreibung:", _description);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, AutoSize = true };
        var ok = new Button { Text = "Speichern", AutoSize = true };
        ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_name.Text)) { MessageBox.Show(this, "Bitte einen Projektnamen eingeben.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (StartDate is DateOnly start && EndDate is DateOnly end && end < start) { MessageBox.Show(this, "Das Enddatum darf nicht vor dem Startdatum liegen.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            DialogResult = DialogResult.OK; Close();
        };
        buttons.Controls.Add(cancel); buttons.Controls.Add(ok);
        root.Controls.Add(buttons, 0, 4); root.SetColumnSpan(buttons, 2);
        AcceptButton = ok; CancelButton = cancel; Controls.Add(root);
    }

    private static void Add(TableLayoutPanel root, int row, string label, Control control)
    {
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(0, 7, 4, 0) }, 0, row);
        root.Controls.Add(control, 1, row);
    }
    private static DateOnly? ReadDate(DateTimePicker picker) => picker.Checked ? DateOnly.FromDateTime(picker.Value.Date) : null;
    private static void SetDate(DateTimePicker picker, DateOnly? value) { picker.Checked = value is not null; if (value is DateOnly date) picker.Value = date.ToDateTime(TimeOnly.MinValue); }
}
