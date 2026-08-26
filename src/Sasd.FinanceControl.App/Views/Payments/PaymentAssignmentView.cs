using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.BankAccounts;
using Sasd.FinanceControl.Application.Categories;
using Sasd.FinanceControl.Application.Payments;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.App.Services;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Payments;

/// <summary>
/// Milestone 5 work queue for explaining imported bank transactions by
/// supplier/category and explicit review status.
/// </summary>
public sealed class PaymentAssignmentView : UserControl
{
    private readonly PaymentAssignmentService _paymentAssignmentService;
    private readonly BankAccountService _bankAccountService;
    private readonly SupplierService _supplierService;
    private readonly CategoryService _categoryService;
    private readonly IUserNotificationService _notifications;
    private readonly ILogger<PaymentAssignmentView> _logger;
    private readonly CancellationTokenSource _lifetime = new();

    private readonly ComboBox _accountCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 270 };
    private readonly ComboBox _statusCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly ComboBox _directionCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
    private readonly TextBox _searchText = new() { Width = 250, PlaceholderText = "Text, Lieferant, Kategorie …" };
    private readonly DateTimePicker _fromPicker = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Width = 120 };
    private readonly DateTimePicker _toPicker = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Width = 120 };
    private readonly DataGridView _grid = new();
    private readonly Label _summaryLabel = new() { AutoSize = true };
    private readonly Button _editButton = new() { Text = "Zuordnung bearbeiten …", AutoSize = true, Enabled = false };

    /// <summary>Initializes the payment-assignment work queue.</summary>
    public PaymentAssignmentView(
        PaymentAssignmentService paymentAssignmentService,
        BankAccountService bankAccountService,
        SupplierService supplierService,
        CategoryService categoryService,
        IUserNotificationService notifications,
        ILogger<PaymentAssignmentView> logger)
    {
        _paymentAssignmentService = paymentAssignmentService;
        _bankAccountService = bankAccountService;
        _supplierService = supplierService;
        _categoryService = categoryService;
        _notifications = notifications;
        _logger = logger;

        Dock = DockStyle.Fill;
        AutoScaleMode = AutoScaleMode.Dpi;
        BuildUi();
        _ = InitializeAsync();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        base.Dispose(disposing);
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        root.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(1100, 0),
            Margin = new Padding(0, 0, 0, 8),
            Text =
                "Milestone 5: Bankbewegungen bleiben unveränderlich. Lieferant, Finanzkategorie, Klärungsstatus " +
                "und interne Notiz werden separat gespeichert. Neue Importe erscheinen automatisch als ungeklärt.",
        }, 0, 0);

        root.Controls.Add(CreateFilterPanel(), 0, 1);
        root.Controls.Add(CreateActionPanel(), 0, 2);
        ConfigureGrid();
        root.Controls.Add(_grid, 0, 3);
        Controls.Add(root);
    }

    private FlowLayoutPanel CreateFilterPanel()
    {
        _statusCombo.Items.AddRange(
        [
            new StatusFilterOption(PaymentResolutionStatus.Unresolved, "Ungeklärt"),
            new StatusFilterOption(null, "Alle Status"),
            new StatusFilterOption(PaymentResolutionStatus.Resolved, "Geklärt"),
            new StatusFilterOption(PaymentResolutionStatus.Ignored, "Nicht relevant"),
        ]);
        _statusCombo.SelectedIndex = 0;

        _directionCombo.Items.AddRange(["Alle", "Soll", "Haben"]);
        _directionCombo.SelectedIndex = 0;

        var filterButton = new Button { Text = "Filtern", AutoSize = true };
        filterButton.Click += async (_, _) => await LoadAsync();

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Padding = new Padding(0, 0, 0, 6),
        };
        panel.Controls.Add(new Label { Text = "Konto:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
        panel.Controls.Add(_accountCombo);
        panel.Controls.Add(_searchText);
        panel.Controls.Add(new Label { Text = "Von:", AutoSize = true, Margin = new Padding(8, 7, 2, 0) });
        panel.Controls.Add(_fromPicker);
        panel.Controls.Add(new Label { Text = "Bis:", AutoSize = true, Margin = new Padding(8, 7, 2, 0) });
        panel.Controls.Add(_toPicker);
        panel.Controls.Add(_directionCombo);
        panel.Controls.Add(_statusCombo);
        panel.Controls.Add(filterButton);
        return panel;
    }

    private FlowLayoutPanel CreateActionPanel()
    {
        _editButton.Click += async (_, _) => await EditSelectedAsync();
        var refreshButton = new Button { Text = "Aktualisieren", AutoSize = true };
        refreshButton.Click += async (_, _) => await ReloadAllAsync();

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Padding = new Padding(0, 0, 0, 8),
        };
        panel.Controls.Add(_editButton);
        panel.Controls.Add(refreshButton);
        _summaryLabel.Margin = new Padding(14, 7, 0, 0);
        panel.Controls.Add(_summaryLabel);
        return panel;
    }

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AutoGenerateColumns = false;
        _grid.RowHeadersVisible = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.SelectionChanged += (_, _) => _editButton.Enabled = GetSelectedTransactionId() is not null;
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await EditSelectedAsync();
            }
        };

        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Datum",
            DataPropertyName = nameof(PaymentRow.Date),
            Width = 90,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Konto",
            DataPropertyName = nameof(PaymentRow.Account),
            Width = 145,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Betrag",
            DataPropertyName = nameof(PaymentRow.Amount),
            Width = 115,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Alignment = DataGridViewContentAlignment.MiddleRight,
            },
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Status",
            DataPropertyName = nameof(PaymentRow.Status),
            Width = 105,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Lieferant",
            DataPropertyName = nameof(PaymentRow.Supplier),
            Width = 180,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Kategorie",
            DataPropertyName = nameof(PaymentRow.Category),
            Width = 145,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Zahlungspartner",
            DataPropertyName = nameof(PaymentRow.Counterparty),
            Width = 180,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Originaltext",
            DataPropertyName = nameof(PaymentRow.Description),
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            MinimumWidth = 240,
        });
    }

    private async Task InitializeAsync()
    {
        try
        {
            await ReloadAccountsAsync();
            await LoadAsync();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Die Zahlungszuordnung konnte nicht initialisiert werden.", exception);
        }
    }

    private async Task ReloadAllAsync()
    {
        await ReloadAccountsAsync();
        await LoadAsync();
    }

    private async Task ReloadAccountsAsync()
    {
        var selectedId = (_accountCombo.SelectedItem as AccountOption)?.Id;
        var accounts = await _bankAccountService.SearchAsync(
            null,
            includeInactive: true,
            cancellationToken: _lifetime.Token);

        _accountCombo.BeginUpdate();
        try
        {
            _accountCombo.Items.Clear();
            _accountCombo.Items.Add(new AccountOption(null, "Alle Konten"));
            foreach (var account in accounts)
            {
                var inactive = account.IsActive ? string.Empty : " [inaktiv]";
                _accountCombo.Items.Add(new AccountOption(
                    account.Id,
                    $"{account.DisplayName} – {account.Iban}{inactive}"));
            }

            _accountCombo.SelectedIndex = 0;
            if (selectedId is Guid id)
            {
                for (var index = 0; index < _accountCombo.Items.Count; index++)
                {
                    if (_accountCombo.Items[index] is AccountOption option && option.Id == id)
                    {
                        _accountCombo.SelectedIndex = index;
                        break;
                    }
                }
            }
        }
        finally
        {
            _accountCombo.EndUpdate();
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            SetBusy(true);
            var accountId = (_accountCombo.SelectedItem as AccountOption)?.Id;
            var direction = _directionCombo.SelectedIndex switch
            {
                1 => "debit",
                2 => "credit",
                _ => null,
            };
            var status = (_statusCombo.SelectedItem as StatusFilterOption)?.Status;

            var items = await _paymentAssignmentService.SearchAsync(
                new PaymentAssignmentSearchCriteria(
                    accountId,
                    _fromPicker.Checked ? DateOnly.FromDateTime(_fromPicker.Value.Date) : null,
                    _toPicker.Checked ? DateOnly.FromDateTime(_toPicker.Value.Date) : null,
                    _searchText.Text,
                    direction,
                    status),
                _lifetime.Token);

            _grid.DataSource = items.Select(item => new PaymentRow(
                item.BankTransactionId,
                item.BookingDate.ToString("dd.MM.yyyy"),
                item.BankAccountDisplayName,
                $"{item.Amount:N2} {item.CurrencyCode}",
                ToStatusText(item.ResolutionStatus),
                item.SupplierName ?? string.Empty,
                item.CategoryName ?? string.Empty,
                item.CounterpartyName ?? string.Empty,
                item.RawDescription)).ToList();

            var statistics = PaymentAssignmentStatistics.From(items);
            _summaryLabel.Text =
                $"Treffer: {statistics.TotalCount}   |   " +
                $"ungeklärt: {statistics.UnresolvedCount}   |   " +
                $"geklärt: {statistics.ResolvedCount}   |   " +
                $"nicht relevant: {statistics.IgnoredCount}";
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Zahlungen konnten nicht geladen werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task EditSelectedAsync()
    {
        var transactionId = GetSelectedTransactionId();
        if (transactionId is null)
        {
            return;
        }

        try
        {
            SetBusy(true);
            var details = await _paymentAssignmentService.GetAsync(transactionId.Value, _lifetime.Token);
            var suppliers = await _supplierService.SearchAsync(
                null,
                includeInactive: true,
                cancellationToken: _lifetime.Token);
            var categories = await _categoryService.GetAllAsync(
                includeInactive: true,
                cancellationToken: _lifetime.Token);

            using var dialog = new PaymentAssignmentDialog(details, suppliers, categories);
            SetBusy(false);
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            SetBusy(true);
            await _paymentAssignmentService.SaveAsync(dialog.CreateRequest(), _lifetime.Token);
            await LoadAsync();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Die Zahlungszuordnung konnte nicht gespeichert werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private int? GetSelectedTransactionId()
    {
        if (_grid.CurrentRow?.DataBoundItem is PaymentRow row)
        {
            return row.TransactionId;
        }

        return null;
    }

    private void SetBusy(bool busy)
    {
        UseWaitCursor = busy;
        _grid.Enabled = !busy;
        _editButton.Enabled = !busy && GetSelectedTransactionId() is not null;
    }

    private void ReportError(string message, Exception exception)
    {
        _logger.LogError(exception, "{Message}", message);
        _notifications.ShowError("Zahlungszuordnung", message + "\r\n\r\n" + exception.Message);
    }

    private static string ToStatusText(PaymentResolutionStatus status)
        => status switch
        {
            PaymentResolutionStatus.Unresolved => "Ungeklärt",
            PaymentResolutionStatus.Resolved => "Geklärt",
            PaymentResolutionStatus.Ignored => "Nicht relevant",
            _ => status.ToString(),
        };

    private sealed record AccountOption(Guid? Id, string DisplayText)
    {
        public override string ToString() => DisplayText;
    }

    private sealed record StatusFilterOption(PaymentResolutionStatus? Status, string DisplayText)
    {
        public override string ToString() => DisplayText;
    }

    private sealed record PaymentRow(
        int TransactionId,
        string Date,
        string Account,
        string Amount,
        string Status,
        string Supplier,
        string Category,
        string Counterparty,
        string Description);
}
