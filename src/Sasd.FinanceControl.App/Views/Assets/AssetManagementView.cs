using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.Assets;
using Sasd.FinanceControl.App.Presentation;
using Sasd.FinanceControl.App.Services;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Assets;

/// <summary>
/// Top-level work surface for the operational asset register.
/// </summary>
/// <remarks>
/// List and detail loading use independent <see cref="AsyncRequestGate"/>
/// instances. This prevents an older, slower search or selection request from
/// overwriting a newer user selection after its asynchronous database read
/// finally completes.
/// </remarks>
public sealed class AssetManagementView : UserControl
{
    private readonly AssetService _service;
    private readonly IUserNotificationService _notifications;
    private readonly ILogger<AssetManagementView> _logger;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly AsyncRequestGate _listRequests = new();
    private readonly AsyncRequestGate _detailRequests = new();

    private readonly TextBox _search = new() { Width = 240 };
    private readonly ComboBox _status = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 150,
    };
    private readonly CheckBox _includeRetired = new()
    {
        Text = "Ausgesonderte anzeigen",
        AutoSize = true,
    };
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AutoGenerateColumns = true,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
    };
    private readonly Label _details = new()
    {
        Dock = DockStyle.Bottom,
        Height = 100,
        AutoEllipsis = true,
        Padding = new Padding(8),
    };

    /// <summary>Initializes the asset-management view.</summary>
    public AssetManagementView(
        AssetService service,
        IUserNotificationService notifications,
        ILogger<AssetManagementView> logger)
    {
        _service = service;
        _notifications = notifications;
        _logger = logger;

        Dock = DockStyle.Fill;
        AutoScaleMode = AutoScaleMode.Dpi;

        BuildUi();
        WireEvents();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            // Cancel the view lifetime first. The request gates are then
            // disposed so no delayed completion can still update controls.
            _lifetime.Cancel();
            _listRequests.Dispose();
            _detailRequests.Dispose();
            _lifetime.Dispose();
        }

        base.Dispose(disposing);
    }

    private void BuildUi()
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(4),
        };

        var refreshButton = new Button { Text = "Aktualisieren", AutoSize = true };
        var addButton = new Button { Text = "Neu", AutoSize = true };
        var editButton = new Button { Text = "Bearbeiten", AutoSize = true };

        foreach (var status in Enum.GetValues<AssetStatus>())
        {
            _status.Items.Add(new StatusOption(status, AssetEditDialog.StatusText(status)));
        }

        _status.Items.Insert(0, new StatusOption(null, "Alle Status"));
        _status.SelectedIndex = 0;

        toolbar.Controls.Add(new Label
        {
            Text = "Suche",
            AutoSize = true,
            Margin = new Padding(3, 8, 3, 3),
        });
        toolbar.Controls.Add(_search);
        toolbar.Controls.Add(_status);
        toolbar.Controls.Add(_includeRetired);
        toolbar.Controls.Add(refreshButton);
        toolbar.Controls.Add(addButton);
        toolbar.Controls.Add(editButton);

        Controls.Add(_grid);
        Controls.Add(_details);
        Controls.Add(toolbar);

        refreshButton.Click += async (_, _) => await LoadAsync();
        addButton.Click += async (_, _) => await CreateAsync();
        editButton.Click += async (_, _) => await EditAsync();
    }

    private void WireEvents()
    {
        _search.KeyDown += async (_, args) =>
        {
            if (args.KeyCode == Keys.Enter)
            {
                args.SuppressKeyPress = true;
                await LoadAsync();
            }
        };

        _status.SelectedIndexChanged += async (_, _) => await LoadAsync();
        _includeRetired.CheckedChanged += async (_, _) => await LoadAsync();
        _grid.SelectionChanged += async (_, _) => await LoadDetailsAsync();
        Load += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync(Guid? selectId = null)
    {
        if (_lifetime.IsCancellationRequested)
        {
            return;
        }

        var request = _listRequests.Begin(_lifetime.Token);

        try
        {
            var statusOption = _status.SelectedItem as StatusOption
                ?? new StatusOption(null, "Alle Status");

            var items = await _service.SearchAsync(
                new AssetSearchCriteria(
                    _search.Text,
                    statusOption.Value,
                    _includeRetired.Checked),
                request.CancellationToken);

            if (!_listRequests.IsCurrent(request.Generation))
            {
                return;
            }

            // Rebinding the grid invalidates a detail request that may still be
            // loading for a row from the previous result set.
            _detailRequests.CancelCurrent();
            _details.Text = string.Empty;

            _grid.DataSource = items
                .Select(item => new Row(
                    item.Id,
                    item.AssetNumber,
                    item.Name,
                    AssetEditDialog.StatusText(item.Status),
                    item.Manufacturer ?? string.Empty,
                    item.Model ?? string.Empty,
                    item.InventoryTag ?? string.Empty,
                    item.Location ?? string.Empty,
                    item.AcquisitionNetValue is decimal value ? $"{value:N2}" : string.Empty,
                    item.HasPurchaseOrderSource ? "Bestellung" : "Manuell"))
                .ToList();

            SelectRow(selectId);
        }
        catch (OperationCanceledException) when (request.CancellationToken.IsCancellationRequested)
        {
            // Expected when a newer filter/search supersedes this request or
            // when the owning view is being disposed.
        }
        catch (Exception exception)
        {
            Report("Assets konnten nicht geladen werden.", exception);
        }
    }

    private void SelectRow(Guid? selectId)
    {
        if (selectId is not Guid id)
        {
            return;
        }

        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.DataBoundItem is Row item && item.Id == id)
            {
                row.Selected = true;
                if (row.Cells.Count > 0)
                {
                    _grid.CurrentCell = row.Cells[0];
                }

                return;
            }
        }
    }

    private async Task LoadDetailsAsync()
    {
        if (_lifetime.IsCancellationRequested)
        {
            return;
        }

        if (_grid.CurrentRow?.DataBoundItem is not Row row)
        {
            _detailRequests.CancelCurrent();
            _details.Text = string.Empty;
            return;
        }

        var request = _detailRequests.Begin(_lifetime.Token);

        try
        {
            var details = await _service.GetAsync(row.Id, request.CancellationToken);
            if (!_detailRequests.IsCurrent(request.Generation))
            {
                return;
            }

            _details.Text =
                $"{details.AssetNumber} – {details.Name} | " +
                $"Seriennr.: {details.SerialNumber ?? "-"} | " +
                $"Verantwortlich: {details.ResponsibleParty ?? "-"} | " +
                $"Garantie: {details.WarrantyEndDate?.ToString("dd.MM.yyyy") ?? "-"}\r\n" +
                $"Herkunft: {(details.Source is null ? "keine Bestellposition" : details.Source.OrderNumber + " / " + details.Source.ItemName)}";
        }
        catch (OperationCanceledException) when (request.CancellationToken.IsCancellationRequested)
        {
            // A later selection superseded this detail request.
        }
        catch (Exception exception)
        {
            // Only report a real failure of the current request. An obsolete
            // request is intentionally silent because the user already moved on.
            if (_detailRequests.IsCurrent(request.Generation))
            {
                _logger.LogError(exception, "Assetdetails konnten nicht geladen werden.");
            }
        }
    }

    private async Task CreateAsync()
    {
        try
        {
            using var dialog = new AssetEditDialog(_service);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.CreateRequest is null)
            {
                return;
            }

            var created = await _service.CreateAsync(dialog.CreateRequest, _lifetime.Token);
            await LoadAsync(created.Id);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Report("Asset konnte nicht angelegt werden.", exception);
        }
    }

    private async Task EditAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not Row row)
        {
            return;
        }

        try
        {
            var current = await _service.GetAsync(row.Id, _lifetime.Token);
            using var dialog = new AssetEditDialog(_service, current);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.UpdateRequest is null)
            {
                return;
            }

            var updated = await _service.UpdateAsync(dialog.UpdateRequest, _lifetime.Token);
            await LoadAsync(updated.Id);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Report("Asset konnte nicht bearbeitet werden.", exception);
        }
    }

    private void Report(string message, Exception exception)
    {
        _logger.LogError(exception, "{Message}", message);
        _notifications.ShowError("Assets", message + Environment.NewLine + exception.Message);
    }

    private sealed record StatusOption(AssetStatus? Value, string Text)
    {
        public override string ToString() => Text;
    }

    private sealed record Row(
        Guid Id,
        string Nummer,
        string Bezeichnung,
        string Status,
        string Hersteller,
        string Modell,
        string Inventar,
        string Standort,
        string Netto,
        string Herkunft);
}
