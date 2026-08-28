using Sasd.FinanceControl.Application.Assets;

namespace Sasd.FinanceControl.App.Views.Assets;

/// <summary>Lets the user select an asset-candidate purchase-order line as immutable provenance.</summary>
public sealed class PurchaseOrderAssetSourceDialog : Form
{
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false };
    public Guid? SelectedPurchaseOrderLineId { get; private set; }

    public PurchaseOrderAssetSourceDialog(IReadOnlyList<AssetSourceCandidate> candidates)
    {
        Text = "Bestellposition als Herkunft auswählen"; StartPosition = FormStartPosition.CenterParent; MinimumSize = new Size(800, 420); ClientSize = new Size(920, 520);
        _grid.DataSource = candidates.Select(c => new Row(c.PurchaseOrderLineId, c.OrderNumber, c.SupplierName, c.ItemName, c.OrderDate.ToString("dd.MM.yyyy"), $"{c.LineNetAmount:N2} {c.CurrencyCode}")).ToList();
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        var ok = new Button { Text = "Übernehmen", AutoSize = true }; var cancel = new Button { Text = "Abbrechen", AutoSize = true, DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => { if (_grid.CurrentRow?.DataBoundItem is Row row) { SelectedPurchaseOrderLineId = row.Id; DialogResult = DialogResult.OK; Close(); } };
        buttons.Controls.Add(ok); buttons.Controls.Add(cancel); Controls.Add(_grid); Controls.Add(buttons); AcceptButton = ok; CancelButton = cancel;
    }
    private sealed record Row(Guid Id, string Bestellung, string Lieferant, string Position, string Datum, string Netto);
}
