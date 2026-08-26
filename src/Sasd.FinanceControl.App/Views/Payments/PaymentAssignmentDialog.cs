using Sasd.FinanceControl.Application.Categories;
using Sasd.FinanceControl.Application.Payments;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Payments;

/// <summary>
/// Editor for the mutable interpretation of one immutable bank transaction.
/// </summary>
public sealed class PaymentAssignmentDialog : Form
{
    private readonly PaymentAssignmentDetails _details;
    private readonly ComboBox _supplierCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox _categoryCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox _statusCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly TextBox _noteText = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ScrollBars = ScrollBars.Vertical,
        MaxLength = 2000,
        Height = 95,
    };
    private readonly Button _saveButton = new() { Text = "Speichern", AutoSize = true };

    /// <summary>Initializes the dialog with transaction details and selectable master data.</summary>
    public PaymentAssignmentDialog(
        PaymentAssignmentDetails details,
        IReadOnlyList<SupplierListItem> suppliers,
        IReadOnlyList<CategoryItem> categories)
    {
        _details = details ?? throw new ArgumentNullException(nameof(details));
        ArgumentNullException.ThrowIfNull(suppliers);
        ArgumentNullException.ThrowIfNull(categories);

        Text = "Zahlung zuordnen";
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(680, 570);
        ClientSize = new Size(760, 640);

        BuildUi();
        PopulateMasterData(suppliers, categories);
        PopulateCurrentValues();
    }

    /// <summary>Creates the application-service request after successful validation.</summary>
    public SavePaymentAssignmentRequest CreateRequest()
    {
        var status = (_statusCombo.SelectedItem as StatusOption)?.Status
            ?? PaymentResolutionStatus.Unresolved;

        // "Ignored" means deliberately not classified. Returning nulls here
        // guarantees the UI cannot accidentally produce a semantically
        // contradictory ignored+supplier/category combination.
        var supplierId = status == PaymentResolutionStatus.Ignored
            ? null
            : (_supplierCombo.SelectedItem as SupplierOption)?.Id;
        var categoryId = status == PaymentResolutionStatus.Ignored
            ? null
            : (_categoryCombo.SelectedItem as CategoryOption)?.Id;

        return new SavePaymentAssignmentRequest(
            _details.BankTransactionId,
            supplierId,
            categoryId,
            status,
            _noteText.Text);
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(14),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(CreateTransactionGroup(), 0, 0);
        root.Controls.Add(CreateExplanationLabel(), 0, 1);
        root.Controls.Add(CreateEditorGroup(), 0, 2);
        root.Controls.Add(CreateButtons(), 0, 3);
        Controls.Add(root);
    }

    private GroupBox CreateTransactionGroup()
    {
        var amountText = $"{_details.Amount:N2} {_details.CurrencyCode}";
        var directionText = _details.Direction == "debit" ? "Soll" : "Haben";
        var counterparty = string.IsNullOrWhiteSpace(_details.CounterpartyName)
            ? "–"
            : _details.CounterpartyName;

        var label = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            MaximumSize = new Size(700, 0),
            Padding = new Padding(8),
            Text =
                $"Datum: {_details.BookingDate:dd.MM.yyyy}    Konto: {_details.BankAccountDisplayName}{Environment.NewLine}" +
                $"Betrag: {amountText} ({directionText})    Zahlungspartner: {counterparty}{Environment.NewLine}" +
                $"Originaltext: {_details.RawDescription}",
        };

        var group = new GroupBox
        {
            Text = "Unveränderliche Bankquelle",
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(8),
            Margin = new Padding(0, 0, 0, 10),
        };
        group.Controls.Add(label);
        return group;
    }

    private static Label CreateExplanationLabel()
        => new()
        {
            AutoSize = true,
            MaximumSize = new Size(710, 0),
            Margin = new Padding(0, 0, 0, 10),
            Text =
                "Die folgenden Angaben erklären die Zahlung fachlich, verändern aber niemals den importierten " +
                "Kontoauszug. Rechnungs-, Vertrags- und Bestellbezüge werden erst aktiviert, sobald diese " +
                "Fachobjekte in den folgenden Milestones existieren.",
        };

    private GroupBox CreateEditorGroup()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Padding = new Padding(8),
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        AddLabeledControl(layout, 0, "Lieferant:", _supplierCombo);
        AddLabeledControl(layout, 1, "Kategorie:", _categoryCombo);
        AddLabeledControl(layout, 2, "Klärungsstatus:", _statusCombo);
        AddLabeledControl(layout, 3, "Interne Notiz:", _noteText);

        _statusCombo.Items.AddRange(
        [
            new StatusOption(PaymentResolutionStatus.Unresolved, "Ungeklärt"),
            new StatusOption(PaymentResolutionStatus.Resolved, "Geklärt"),
            new StatusOption(PaymentResolutionStatus.Ignored, "Nicht relevant"),
        ]);
        _statusCombo.SelectedIndexChanged += (_, _) => UpdateEnabledState();

        var group = new GroupBox
        {
            Text = "Fachliche Zuordnung",
            Dock = DockStyle.Fill,
            Padding = new Padding(8),
        };
        group.Controls.Add(layout);
        return group;
    }

    private FlowLayoutPanel CreateButtons()
    {
        var cancelButton = new Button
        {
            Text = "Abbrechen",
            AutoSize = true,
            DialogResult = DialogResult.Cancel,
        };
        _saveButton.Click += OnSaveClick;

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 12, 0, 0),
        };
        panel.Controls.Add(_saveButton);
        panel.Controls.Add(cancelButton);

        AcceptButton = _saveButton;
        CancelButton = cancelButton;
        return panel;
    }

    private void PopulateMasterData(
        IReadOnlyList<SupplierListItem> suppliers,
        IReadOnlyList<CategoryItem> categories)
    {
        _supplierCombo.Items.Add(new SupplierOption(null, "– kein Lieferant –"));
        foreach (var supplier in suppliers
                     .OrderBy(item => item.SupplierName, StringComparer.CurrentCultureIgnoreCase))
        {
            var inactive = supplier.IsActive ? string.Empty : " [inaktiv]";
            _supplierCombo.Items.Add(new SupplierOption(
                supplier.Id,
                $"{supplier.SupplierNumber} – {supplier.SupplierName}{inactive}"));
        }

        _categoryCombo.Items.Add(new CategoryOption(null, "– keine Kategorie –"));
        foreach (var category in categories
                     .OrderBy(item => item.ParentName)
                     .ThenBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var path = string.IsNullOrWhiteSpace(category.ParentName)
                ? category.Name
                : $"{category.ParentName} / {category.Name}";
            var inactive = category.IsActive ? string.Empty : " [inaktiv]";
            _categoryCombo.Items.Add(new CategoryOption(category.Id, path + inactive));
        }
    }

    private void PopulateCurrentValues()
    {
        SelectById(_supplierCombo, _details.SupplierId);
        SelectById(_categoryCombo, _details.CategoryId);

        for (var index = 0; index < _statusCombo.Items.Count; index++)
        {
            if (_statusCombo.Items[index] is StatusOption option &&
                option.Status == _details.ResolutionStatus)
            {
                _statusCombo.SelectedIndex = index;
                break;
            }
        }

        if (_statusCombo.SelectedIndex < 0)
        {
            _statusCombo.SelectedIndex = 0;
        }

        _noteText.Text = _details.Note ?? string.Empty;
        UpdateEnabledState();
    }

    private void OnSaveClick(object? sender, EventArgs e)
    {
        var request = CreateRequest();
        if (request.ResolutionStatus == PaymentResolutionStatus.Resolved &&
            request.SupplierId is null &&
            request.CategoryId is null)
        {
            MessageBox.Show(
                this,
                "Eine geklärte Zahlung benötigt mindestens einen Lieferanten oder eine Kategorie.",
                "Zahlungszuordnung",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    private void UpdateEnabledState()
    {
        var ignored = (_statusCombo.SelectedItem as StatusOption)?.Status == PaymentResolutionStatus.Ignored;
        _supplierCombo.Enabled = !ignored;
        _categoryCombo.Enabled = !ignored;
    }

    private static void AddLabeledControl(TableLayoutPanel layout, int row, string labelText, Control control)
    {
        layout.Controls.Add(new Label
        {
            Text = labelText,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(3, 8, 8, 8),
        }, 0, row);
        control.Margin = new Padding(3, 5, 3, 5);
        layout.Controls.Add(control, 1, row);
    }

    private static void SelectById(ComboBox comboBox, Guid? id)
    {
        for (var index = 0; index < comboBox.Items.Count; index++)
        {
            var itemId = comboBox.Items[index] switch
            {
                SupplierOption supplier => supplier.Id,
                CategoryOption category => category.Id,
                _ => null,
            };

            if (itemId == id)
            {
                comboBox.SelectedIndex = index;
                return;
            }
        }

        comboBox.SelectedIndex = 0;
    }

    private sealed record SupplierOption(Guid? Id, string DisplayText)
    {
        public override string ToString() => DisplayText;
    }

    private sealed record CategoryOption(Guid? Id, string DisplayText)
    {
        public override string ToString() => DisplayText;
    }

    private sealed record StatusOption(PaymentResolutionStatus Status, string DisplayText)
    {
        public override string ToString() => DisplayText;
    }
}
