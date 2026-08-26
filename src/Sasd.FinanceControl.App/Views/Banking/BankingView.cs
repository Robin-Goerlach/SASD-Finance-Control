using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.BankAccounts;
using Sasd.FinanceControl.Application.Banking;
using Sasd.FinanceControl.App.Services;
using Sasd.FinanceControl.App.Views.MasterData;

namespace Sasd.FinanceControl.App.Views.Banking;

/// <summary>
/// Banking workspace for immutable CSV imports, manually finalized statements,
/// transaction search and bank-account master data.
/// </summary>
public sealed class BankingView : UserControl
{
    private readonly BankingService _bankingService;
    private readonly BankAccountService _bankAccountService;
    private readonly IUserNotificationService _notifications;
    private readonly ILogger<BankingView> _logger;
    private readonly ILoggerFactory _loggerFactory;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly ComboBox _accountCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
    private readonly TextBox _searchText = new() { Width = 260, PlaceholderText = "Text, IBAN oder Referenz …" };
    private readonly DateTimePicker _fromPicker = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Width = 120 };
    private readonly DateTimePicker _toPicker = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Width = 120 };
    private readonly ComboBox _directionCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 105 };
    private readonly DataGridView _transactionGrid = new();
    private readonly DataGridView _statementGrid = new();
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };

    /// <summary>Initializes the Banking workspace.</summary>
    public BankingView(
        BankingService bankingService,
        BankAccountService bankAccountService,
        IUserNotificationService notifications,
        ILogger<BankingView> logger,
        ILoggerFactory loggerFactory)
    {
        _bankingService = bankingService;
        _bankAccountService = bankAccountService;
        _notifications = notifications;
        _logger = logger;
        _loggerFactory = loggerFactory;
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
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(1100, 0),
            Text = "Kontoauszüge können importiert oder manuell erfasst werden. Erst beim Abschluss werden manuelle Daten unveränderlich; dabei archiviert Finance Control einen erzeugten CSV-Nachweis. Identische Transaktionen werden per SHA-256-Fingerprint wiederverwendet. Fachliche Zuordnungen bleiben im separaten Bereich „Zahlungszuordnung“.",
            Margin = new Padding(0, 0, 0, 8),
        }, 0, 0);

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(0, 0, 0, 8) };
        toolbar.Controls.Add(new Label { Text = "Konto:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
        toolbar.Controls.Add(_accountCombo);
        var importButton = new Button { Text = "CSV importieren …", AutoSize = true };
        importButton.Click += async (_, _) => await ImportCsvAsync();
        toolbar.Controls.Add(importButton);
        var manualButton = new Button { Text = "Manuell erfassen …", AutoSize = true };
        manualButton.Click += async (_, _) => await CaptureManualStatementAsync();
        toolbar.Controls.Add(manualButton);
        var refreshButton = new Button { Text = "Aktualisieren", AutoSize = true };
        refreshButton.Click += async (_, _) => await ReloadAllAsync();
        toolbar.Controls.Add(refreshButton);
        root.Controls.Add(toolbar, 0, 1);

        ConfigureTransactionsTab();
        ConfigureStatementsTab();
        var masterTab = new TabPage("Bankkonten") { Padding = new Padding(6) };
        masterTab.Controls.Add(new BankAccountMasterDataView(
            _bankAccountService,
            _notifications,
            _loggerFactory.CreateLogger<BankAccountMasterDataView>()));
        _tabs.TabPages.Add(masterTab);
        root.Controls.Add(_tabs, 0, 2);
        Controls.Add(root);
    }

    private void ConfigureTransactionsTab()
    {
        var page = new TabPage("Umsätze") { Padding = new Padding(6) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        var filter = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        _directionCombo.Items.AddRange(["Alle", "Soll", "Haben"]);
        _directionCombo.SelectedIndex = 0;
        filter.Controls.AddRange([
            _searchText,
            new Label { Text = "Von:", AutoSize = true, Margin = new Padding(8,7,2,0) }, _fromPicker,
            new Label { Text = "Bis:", AutoSize = true, Margin = new Padding(8,7,2,0) }, _toPicker,
            _directionCombo,
        ]);
        var searchButton = new Button { Text = "Filtern", AutoSize = true };
        searchButton.Click += async (_, _) => await LoadTransactionsAsync();
        filter.Controls.Add(searchButton);
        layout.Controls.Add(filter, 0, 0);
        ConfigureTransactionGrid();
        layout.Controls.Add(_transactionGrid, 0, 1);
        page.Controls.Add(layout);
        _tabs.TabPages.Add(page);
    }

    private void ConfigureStatementsTab()
    {
        var page = new TabPage("Kontoauszüge") { Padding = new Padding(6) };
        _statementGrid.Dock = DockStyle.Fill;
        _statementGrid.ReadOnly = true;
        _statementGrid.AllowUserToAddRows = false;
        _statementGrid.AllowUserToDeleteRows = false;
        _statementGrid.AutoGenerateColumns = false;
        _statementGrid.RowHeadersVisible = false;
        _statementGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _statementGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Konto", DataPropertyName = nameof(StatementRow.Account), Width = 160 });
        _statementGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zeitraum", DataPropertyName = nameof(StatementRow.Period), Width = 170 });
        _statementGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Auszugsnr.", DataPropertyName = nameof(StatementRow.Number), Width = 105 });
        _statementGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Herkunft", DataPropertyName = nameof(StatementRow.Source), Width = 85 });
        _statementGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nachweis/Datei", DataPropertyName = nameof(StatementRow.File), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 200 });
        _statementGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Umsätze", DataPropertyName = nameof(StatementRow.Count), Width = 70 });
        _statementGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Importiert", DataPropertyName = nameof(StatementRow.Imported), Width = 140 });
        _statementGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "SHA-256", DataPropertyName = nameof(StatementRow.Hash), Width = 135 });
        page.Controls.Add(_statementGrid);
        _tabs.TabPages.Add(page);
    }

    private void ConfigureTransactionGrid()
    {
        _transactionGrid.Dock = DockStyle.Fill;
        _transactionGrid.ReadOnly = true;
        _transactionGrid.AllowUserToAddRows = false;
        _transactionGrid.AllowUserToDeleteRows = false;
        _transactionGrid.AutoGenerateColumns = false;
        _transactionGrid.RowHeadersVisible = false;
        _transactionGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _transactionGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Datum", DataPropertyName = nameof(TransactionRow.Date), Width = 90 });
        _transactionGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Konto", DataPropertyName = nameof(TransactionRow.Account), Width = 145 });
        _transactionGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Betrag", DataPropertyName = nameof(TransactionRow.Amount), Width = 115, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight } });
        _transactionGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Soll/Haben", DataPropertyName = nameof(TransactionRow.Direction), Width = 80 });
        _transactionGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zahlungspartner", DataPropertyName = nameof(TransactionRow.Counterparty), Width = 190 });
        _transactionGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Originaltext", DataPropertyName = nameof(TransactionRow.Description), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 260 });
        _transactionGrid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Storno", DataPropertyName = nameof(TransactionRow.Reversal), Width = 55 });
    }

    private async Task InitializeAsync()
    {
        try
        {
            await ReloadAccountsAsync();
            await ReloadAllAsync();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception exception) { ReportError("Banking konnte nicht initialisiert werden.", exception); }
    }

    private async Task ReloadAccountsAsync()
    {
        var selectedId = (_accountCombo.SelectedItem as AccountOption)?.Id;
        var accounts = await _bankAccountService.SearchAsync(null, includeInactive: true, cancellationToken: _lifetime.Token);
        _accountCombo.BeginUpdate();
        try
        {
            _accountCombo.Items.Clear();
            _accountCombo.Items.Add(new AccountOption(null, "Alle Konten", null));
            foreach (var account in accounts)
            {
                var suffix = account.IsActive ? string.Empty : " [inaktiv]";
                _accountCombo.Items.Add(new AccountOption(
                    account.Id,
                    $"{account.DisplayName} – {account.Iban}{suffix}",
                    account.CurrencyCode));
            }
            _accountCombo.SelectedIndex = 0;
            if (selectedId is Guid id)
            {
                for (var i = 0; i < _accountCombo.Items.Count; i++)
                    if (_accountCombo.Items[i] is AccountOption option && option.Id == id) _accountCombo.SelectedIndex = i;
            }
        }
        finally { _accountCombo.EndUpdate(); }
    }

    private async Task ImportCsvAsync()
    {
        var accountId = (_accountCombo.SelectedItem as AccountOption)?.Id;
        if (accountId is null)
        {
            _notifications.ShowError("Banking", "Bitte vor dem Import genau ein Bankkonto auswählen.");
            return;
        }
        using var dialog = new OpenFileDialog { Title = "CSV-Kontoauszug auswählen", Filter = "CSV-Dateien|*.csv;*.txt|Alle Dateien|*.*", CheckFileExists = true };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        try
        {
            SetBusy(true);
            var preview = await _bankingService.PreviewCsvImportAsync(accountId.Value, dialog.FileName, _lifetime.Token);
            using var previewDialog = new BankStatementImportPreviewDialog(preview);
            if (previewDialog.ShowDialog(FindForm()) != DialogResult.OK) return;
            var result = await _bankingService.ImportCsvAsync(accountId.Value, dialog.FileName, _lifetime.Token);
            _notifications.ShowInformation("Banking", result.WasAlreadyImported
                ? "Dieser Kontoauszug war bereits importiert. Es wurden keine zweiten Bankbewegungen angelegt."
                : $"Kontoauszug importiert: {result.TransactionCount} Zeilen, {result.NewTransactionCount} neue und {result.ReusedTransactionCount} bereits bekannte Transaktionen.");
            await ReloadAllAsync();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (InvalidDataException exception) { _notifications.ShowError("CSV-Kontoauszug", exception.Message); }
        catch (Exception exception) { ReportError("Der Kontoauszug konnte nicht importiert werden.", exception); }
        finally { SetBusy(false); }
    }

    private async Task CaptureManualStatementAsync()
    {
        var account = _accountCombo.SelectedItem as AccountOption;
        if (account?.Id is not Guid accountId || string.IsNullOrWhiteSpace(account.CurrencyCode))
        {
            _notifications.ShowError("Banking", "Bitte vor der manuellen Erfassung genau ein Bankkonto auswählen.");
            return;
        }

        using var dialog = new ManualBankStatementDialog(accountId, account.DisplayText, account.CurrencyCode);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK || dialog.Request is null)
        {
            return;
        }

        try
        {
            SetBusy(true);
            var result = await _bankingService.CreateManualStatementAsync(dialog.Request, _lifetime.Token);
            _notifications.ShowInformation(
                "Banking",
                result.WasAlreadyImported
                    ? "Dieser manuell erfasste Kontoauszug war inhaltsgleich bereits vorhanden."
                    : $"Manueller Kontoauszug abgeschlossen: {result.TransactionCount} Buchungen, {result.NewTransactionCount} neue und {result.ReusedTransactionCount} bereits bekannte Transaktionen.");
            await ReloadAllAsync();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportError("Der manuelle Kontoauszug konnte nicht abgeschlossen werden.", exception);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task ReloadAllAsync()
    {
        await ReloadAccountsAsync();
        await LoadTransactionsAsync();
        await LoadStatementsAsync();
    }

    private async Task LoadTransactionsAsync()
    {
        try
        {
            SetBusy(true);
            var accountId = (_accountCombo.SelectedItem as AccountOption)?.Id;
            var direction = _directionCombo.SelectedIndex switch { 1 => "debit", 2 => "credit", _ => null };
            var items = await _bankingService.SearchTransactionsAsync(new BankTransactionSearchCriteria(
                accountId,
                _fromPicker.Checked ? DateOnly.FromDateTime(_fromPicker.Value.Date) : null,
                _toPicker.Checked ? DateOnly.FromDateTime(_toPicker.Value.Date) : null,
                _searchText.Text,
                direction), _lifetime.Token);
            _transactionGrid.DataSource = items.Select(item => new TransactionRow(
                item.BookingDate.ToString("dd.MM.yyyy"), item.BankAccountDisplayName,
                $"{item.Amount:N2} {item.CurrencyCode}", item.Direction == "debit" ? "Soll" : "Haben",
                item.CounterpartyName ?? string.Empty, item.RawDescription, item.IsReversal)).ToList();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception exception) { ReportError("Banktransaktionen konnten nicht geladen werden.", exception); }
        finally { SetBusy(false); }
    }

    private async Task LoadStatementsAsync()
    {
        try
        {
            SetBusy(true);
            var accountId = (_accountCombo.SelectedItem as AccountOption)?.Id;
            var items = await _bankingService.SearchStatementsAsync(new BankStatementSearchCriteria(accountId, null), _lifetime.Token);
            _statementGrid.DataSource = items.Select(item => new StatementRow(
                item.BankAccountDisplayName,
                $"{item.PeriodFrom?.ToString("dd.MM.yyyy") ?? "?"} – {item.PeriodTo?.ToString("dd.MM.yyyy") ?? "?"}",
                item.StatementNumber ?? string.Empty,
                item.ImportSource.Equals("Manual", StringComparison.OrdinalIgnoreCase) ? "Manuell" : item.ImportSource,
                item.SourceFileName,
                item.TransactionCount,
                item.ImportedAtUtc.LocalDateTime.ToString("dd.MM.yyyy HH:mm"),
                item.FileSha256[..12] + "…")).ToList();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception exception) { ReportError("Kontoauszüge konnten nicht geladen werden.", exception); }
        finally { SetBusy(false); }
    }

    private void SetBusy(bool busy)
    {
        UseWaitCursor = busy;
        _tabs.Enabled = !busy;
    }

    private void ReportError(string message, Exception exception)
    {
        _logger.LogError(exception, "{Message}", message);
        _notifications.ShowError("Banking", message + "\r\n\r\n" + exception.Message);
    }

    private sealed record AccountOption(Guid? Id, string DisplayText, string? CurrencyCode) { public override string ToString() => DisplayText; }
    private sealed record TransactionRow(string Date, string Account, string Amount, string Direction, string Counterparty, string Description, bool Reversal);
    private sealed record StatementRow(string Account, string Period, string Number, string Source, string File, int Count, string Imported, string Hash);
}
