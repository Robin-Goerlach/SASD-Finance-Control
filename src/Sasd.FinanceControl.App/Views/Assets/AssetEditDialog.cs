using Sasd.FinanceControl.Application.Assets;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Assets;

/// <summary>
/// Modal editor for one operational asset.
/// </summary>
/// <remarks>
/// Procurement provenance can only be selected while an asset is created.
/// Once persisted, the origin is historical evidence and is intentionally
/// immutable in both the Application and SQLite layers.
/// </remarks>
public sealed class AssetEditDialog : Form
{
    private readonly AssetService _service;
    private readonly AssetDetails? _existing;

    private readonly TextBox _name = new();
    private readonly TextBox _manufacturer = new();
    private readonly TextBox _model = new();
    private readonly TextBox _serialNumber = new();
    private readonly TextBox _inventoryTag = new();
    private readonly TextBox _location = new();
    private readonly TextBox _responsibleParty = new();
    private readonly TextBox _notes = new()
    {
        Multiline = true,
        Height = 70,
        ScrollBars = ScrollBars.Vertical,
    };

    private readonly ComboBox _status = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
    };

    private readonly CheckBox _hasAcquisitionDate = new() { Text = "Anschaffungsdatum" };
    private readonly CheckBox _hasAcquisitionValue = new() { Text = "Netto-Anschaffungswert" };
    private readonly CheckBox _hasWarrantyEndDate = new() { Text = "Garantieende" };
    private readonly DateTimePicker _acquisitionDate = new() { Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _warrantyEndDate = new() { Format = DateTimePickerFormat.Short };
    private readonly NumericUpDown _acquisitionValue = new()
    {
        DecimalPlaces = 2,
        Maximum = 1_000_000_000m,
        ThousandsSeparator = true,
    };

    private readonly Label _source = new()
    {
        AutoSize = true,
        MaximumSize = new Size(650, 0),
    };

    private Guid? _sourcePurchaseOrderLineId;

    /// <summary>Initializes the asset editor.</summary>
    public AssetEditDialog(AssetService service, AssetDetails? existing = null)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _existing = existing;

        Text = existing is null ? "Asset anlegen" : "Asset bearbeiten";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 700);
        AutoScroll = true;
        AutoScaleMode = AutoScaleMode.Dpi;

        PopulateStatusOptions();
        BuildUi();

        if (existing is null)
        {
            _source.Text = "Keine Bestellherkunft (optional)";
        }
        else
        {
            LoadExisting(existing);
        }
    }

    /// <summary>Gets the validated create request after a successful save action.</summary>
    public CreateAssetRequest? CreateRequest { get; private set; }

    /// <summary>Gets the validated update request after a successful save action.</summary>
    public UpdateAssetRequest? UpdateRequest { get; private set; }

    private void PopulateStatusOptions()
    {
        foreach (var status in Enum.GetValues<AssetStatus>())
        {
            _status.Items.Add(new StatusOption(status, StatusText(status)));
        }

        if (_status.Items.Count > 0)
        {
            _status.SelectedIndex = 0;
        }
    }

    private void BuildUi()
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            Padding = new Padding(12),
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        AddRow(table, "Bezeichnung *", _name);
        AddRow(table, "Status", _status);
        AddRow(table, "Hersteller", _manufacturer);
        AddRow(table, "Modell", _model);
        AddRow(table, "Seriennummer", _serialNumber);
        AddRow(table, "Inventarkennzeichen", _inventoryTag);
        AddRow(table, "Standort", _location);
        AddRow(table, "Verantwortlich", _responsibleParty);
        AddRow(table, string.Empty, _hasAcquisitionDate);
        AddRow(table, string.Empty, _acquisitionDate);
        AddRow(table, string.Empty, _hasAcquisitionValue);
        AddRow(table, string.Empty, _acquisitionValue);
        AddRow(table, string.Empty, _hasWarrantyEndDate);
        AddRow(table, string.Empty, _warrantyEndDate);

        var sourcePanel = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            WrapContents = true,
        };
        var chooseSource = new Button
        {
            Text = "Bestellposition wählen …",
            AutoSize = true,
        };
        chooseSource.Click += async (_, _) => await ChooseSourceAsync();
        sourcePanel.Controls.Add(chooseSource);
        sourcePanel.Controls.Add(_source);
        AddRow(table, "Herkunft", sourcePanel);
        AddRow(table, "Notizen", _notes);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 50,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8),
        };
        var save = new Button { Text = "Speichern", AutoSize = true };
        var cancel = new Button
        {
            Text = "Abbrechen",
            AutoSize = true,
            DialogResult = DialogResult.Cancel,
        };
        save.Click += (_, _) => Save();
        buttons.Controls.AddRange([save, cancel]);

        Controls.Add(table);
        Controls.Add(buttons);
        AcceptButton = save;
        CancelButton = cancel;

        // The check boxes determine whether the corresponding optional value
        // is part of the request. Disabling the editor makes that relation
        // visible and avoids accidentally persisting an unchecked value.
        _hasAcquisitionDate.CheckedChanged += (_, _) => UpdateOptionalEditors();
        _hasAcquisitionValue.CheckedChanged += (_, _) => UpdateOptionalEditors();
        _hasWarrantyEndDate.CheckedChanged += (_, _) => UpdateOptionalEditors();
        UpdateOptionalEditors();

        if (_existing is not null)
        {
            // Origin is historical evidence and cannot be replaced later.
            chooseSource.Enabled = false;
        }
    }

    private void LoadExisting(AssetDetails existing)
    {
        _name.Text = existing.Name;
        SelectStatus(existing.Status);
        _manufacturer.Text = existing.Manufacturer ?? string.Empty;
        _model.Text = existing.Model ?? string.Empty;
        _serialNumber.Text = existing.SerialNumber ?? string.Empty;
        _inventoryTag.Text = existing.InventoryTag ?? string.Empty;
        _location.Text = existing.Location ?? string.Empty;
        _responsibleParty.Text = existing.ResponsibleParty ?? string.Empty;
        _notes.Text = existing.Notes ?? string.Empty;

        SetOptionalDate(_hasAcquisitionDate, _acquisitionDate, existing.AcquisitionDate);
        if (existing.AcquisitionNetValue is decimal value)
        {
            _hasAcquisitionValue.Checked = true;
            _acquisitionValue.Value = Math.Min(_acquisitionValue.Maximum, value);
        }

        SetOptionalDate(_hasWarrantyEndDate, _warrantyEndDate, existing.WarrantyEndDate);
        _sourcePurchaseOrderLineId = existing.SourcePurchaseOrderLineId;
        _source.Text = existing.Source is null
            ? "Keine Bestellherkunft"
            : $"{existing.Source.OrderNumber} – {existing.Source.ItemName}";
        UpdateOptionalEditors();
    }

    private async Task ChooseSourceAsync()
    {
        try
        {
            var candidates = await _service.SearchSourceCandidatesAsync(null);
            using var dialog = new PurchaseOrderAssetSourceDialog(candidates);
            if (dialog.ShowDialog(this) != DialogResult.OK
                || dialog.SelectedPurchaseOrderLineId is not Guid selectedId)
            {
                return;
            }

            var selected = candidates.First(candidate => candidate.PurchaseOrderLineId == selectedId);
            _sourcePurchaseOrderLineId = selected.PurchaseOrderLineId;
            _source.Text = $"{selected.OrderNumber} – {selected.SupplierName} – {selected.ItemName}";
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                this,
                exception.Message,
                "Asset-Herkunft",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void Save()
    {
        try
        {
            var status = (_status.SelectedItem as StatusOption)?.Value
                ?? throw new ArgumentException("Bitte einen Asset-Status auswählen.");
            DateOnly? acquisitionDate = _hasAcquisitionDate.Checked
                ? DateOnly.FromDateTime(_acquisitionDate.Value.Date)
                : null;
            decimal? acquisitionValue = _hasAcquisitionValue.Checked
                ? _acquisitionValue.Value
                : null;
            DateOnly? warrantyEndDate = _hasWarrantyEndDate.Checked
                ? DateOnly.FromDateTime(_warrantyEndDate.Value.Date)
                : null;

            if (_existing is null)
            {
                CreateRequest = new CreateAssetRequest(
                    _name.Text,
                    status,
                    NullIfWhiteSpace(_manufacturer.Text),
                    NullIfWhiteSpace(_model.Text),
                    NullIfWhiteSpace(_serialNumber.Text),
                    NullIfWhiteSpace(_inventoryTag.Text),
                    NullIfWhiteSpace(_location.Text),
                    NullIfWhiteSpace(_responsibleParty.Text),
                    acquisitionDate,
                    acquisitionValue,
                    warrantyEndDate,
                    _sourcePurchaseOrderLineId,
                    NullIfWhiteSpace(_notes.Text));
            }
            else
            {
                UpdateRequest = new UpdateAssetRequest(
                    _existing.Id,
                    _name.Text,
                    status,
                    NullIfWhiteSpace(_manufacturer.Text),
                    NullIfWhiteSpace(_model.Text),
                    NullIfWhiteSpace(_serialNumber.Text),
                    NullIfWhiteSpace(_inventoryTag.Text),
                    NullIfWhiteSpace(_location.Text),
                    NullIfWhiteSpace(_responsibleParty.Text),
                    acquisitionDate,
                    acquisitionValue,
                    warrantyEndDate,
                    NullIfWhiteSpace(_notes.Text));
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                this,
                exception.Message,
                "Asset",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void UpdateOptionalEditors()
    {
        _acquisitionDate.Enabled = _hasAcquisitionDate.Checked;
        _acquisitionValue.Enabled = _hasAcquisitionValue.Checked;
        _warrantyEndDate.Enabled = _hasWarrantyEndDate.Checked;
    }

    private static void AddRow(TableLayoutPanel table, string label, Control control)
    {
        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(3, 8, 3, 3),
        }, 0, row);
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(3, 4, 3, 4);
        table.Controls.Add(control, 1, row);
    }

    private void SelectStatus(AssetStatus status)
    {
        for (var index = 0; index < _status.Items.Count; index++)
        {
            // Items can technically contain null, therefore use a pattern
            // instead of an unchecked cast. This removes the M12 nullable
            // warnings CS8600/CS8602 without suppressing the analyzer.
            if (_status.Items[index] is StatusOption option && option.Value == status)
            {
                _status.SelectedIndex = index;
                return;
            }
        }
    }

    private static void SetOptionalDate(
        CheckBox checkBox,
        DateTimePicker picker,
        DateOnly? value)
    {
        if (value is not DateOnly date)
        {
            return;
        }

        checkBox.Checked = true;
        picker.Value = date.ToDateTime(TimeOnly.MinValue);
    }

    private static string? NullIfWhiteSpace(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record StatusOption(AssetStatus Value, string Text)
    {
        public override string ToString() => Text;
    }

    /// <summary>Maps an asset lifecycle status to its German UI caption.</summary>
    internal static string StatusText(AssetStatus status)
        => status switch
        {
            AssetStatus.Planned => "Geplant",
            AssetStatus.InUse => "Im Einsatz",
            AssetStatus.InStorage => "Eingelagert",
            AssetStatus.Maintenance => "Wartung",
            AssetStatus.Retired => "Außer Betrieb",
            AssetStatus.Disposed => "Entsorgt",
            AssetStatus.Lost => "Verloren",
            _ => status.ToString(),
        };
}
