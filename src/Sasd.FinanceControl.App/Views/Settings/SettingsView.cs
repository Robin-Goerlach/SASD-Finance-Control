using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.Operations;
using Sasd.FinanceControl.App.Configuration;
using Sasd.FinanceControl.App.Services;

namespace Sasd.FinanceControl.App.Views.Settings;

/// <summary>
/// Milestone 11 workspace for safe operational settings and verified local backups.
/// </summary>
/// <remarks>
/// Settings that influence startup behavior are persisted for the next restart.
/// Backup creation itself uses the values currently visible in the form so the
/// operator can make a one-off backup without restarting the application.
/// </remarks>
public sealed class SettingsView : UserControl
{
    private readonly FinanceControlOptions _options;
    private readonly ApplicationPaths _paths;
    private readonly UserSettingsService _settingsService;
    private readonly IOperationalBackupService _backupService;
    private readonly IUserNotificationService _notifications;
    private readonly ILogger<SettingsView> _logger;
    private readonly CancellationTokenSource _lifetime = new();

    private readonly TextBox _environmentTextBox = new() { Width = 220 };
    private readonly CheckBox _singleInstanceCheckBox = new() { Text = "Nur eine Instanz pro Windows-Sitzung", AutoSize = true };
    private readonly ComboBox _minimumLogLevelComboBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly CheckBox _includeLogsCheckBox = new() { Text = "Logs in Backups aufnehmen", AutoSize = true };
    private readonly NumericUpDown _retentionNumeric = new() { Minimum = 1, Maximum = 1000, Width = 90 };
    private readonly Button _saveSettingsButton = new() { Text = "Einstellungen speichern", AutoSize = true };
    private readonly Label _settingsStatusLabel = new() { AutoSize = true };

    private readonly Button _createBackupButton = new() { Text = "Backup jetzt erstellen", AutoSize = true };
    private readonly Button _refreshBackupsButton = new() { Text = "Liste aktualisieren", AutoSize = true };
    private readonly Button _verifyBackupButton = new() { Text = "Ausgewähltes Backup prüfen", AutoSize = true };
    private readonly Button _openBackupFolderButton = new() { Text = "Backup-Ordner öffnen", AutoSize = true };
    private readonly Label _backupStatusLabel = new() { AutoSize = true };
    private readonly DataGridView _backupGrid = CreateReadOnlyGrid();

    /// <summary>Initializes the settings and backup workspace.</summary>
    public SettingsView(
        FinanceControlOptions options,
        ApplicationPaths paths,
        UserSettingsService settingsService,
        IOperationalBackupService backupService,
        IUserNotificationService notifications,
        ILogger<SettingsView> logger)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _paths = paths ?? throw new ArgumentNullException(nameof(paths));
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        Dock = DockStyle.Fill;
        AutoScaleMode = AutoScaleMode.Dpi;

        ConfigureControls();
        BuildUi();
        WireEvents();
        LoadCurrentSettings();
        _ = RefreshBackupsAsync();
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

    private void ConfigureControls()
    {
        _minimumLogLevelComboBox.Items.AddRange(
        [
            Microsoft.Extensions.Logging.LogLevel.Trace,
            Microsoft.Extensions.Logging.LogLevel.Debug,
            Microsoft.Extensions.Logging.LogLevel.Information,
            Microsoft.Extensions.Logging.LogLevel.Warning,
            Microsoft.Extensions.Logging.LogLevel.Error,
            Microsoft.Extensions.Logging.LogLevel.Critical,
        ]);

        _backupGrid.AutoGenerateColumns = false;
        _backupGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Erstellt (UTC)",
            DataPropertyName = nameof(BackupGridRow.CreatedAtUtc),
            Width = 155,
        });
        _backupGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Datei",
            DataPropertyName = nameof(BackupGridRow.FileName),
            Width = 310,
        });
        _backupGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Größe",
            DataPropertyName = nameof(BackupGridRow.SizeText),
            Width = 100,
        });
        _backupGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Pfad",
            DataPropertyName = nameof(BackupGridRow.FullPath),
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
        });
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
        };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 48F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 52F));

        root.Controls.Add(CreateSettingsGroup(), 0, 0);
        root.Controls.Add(CreateBackupGroup(), 0, 1);
        Controls.Add(root);
    }

    private Control CreateSettingsGroup()
    {
        var group = new GroupBox
        {
            Text = "Betrieb & Einstellungen",
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 10,
            AutoScroll = true,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        var row = 0;
        AddRow(layout, ref row, "Anwendung:", new Label { AutoSize = true, Text = _options.ApplicationName });
        AddRow(layout, ref row, "Umgebung:", _environmentTextBox);
        AddRow(layout, ref row, "Instanzschutz:", _singleInstanceCheckBox);
        AddRow(layout, ref row, "Minimum Log-Level:", _minimumLogLevelComboBox);
        AddRow(layout, ref row, "Backup-Inhalt:", _includeLogsCheckBox);
        AddRow(layout, ref row, "Backup-Aufbewahrung:", CreateRetentionPanel());
        AddRow(layout, ref row, "Datenstamm:", CreatePathLabel(_paths.DataRoot));
        AddRow(layout, ref row, "SQLite-Datenbank:", CreatePathLabel(_paths.DatabaseFilePath));
        AddRow(layout, ref row, "Benutzereinstellungen:", CreatePathLabel(ConfigurationLoader.UserSettingsFilePath));

        var actionPanel = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
        actionPanel.Controls.Add(_saveSettingsButton);
        actionPanel.Controls.Add(new Label
        {
            AutoSize = true,
            Padding = new Padding(8, 6, 0, 0),
            Text = "Startup-Einstellungen werden nach einem Neustart aktiv.",
        });
        actionPanel.Controls.Add(_settingsStatusLabel);
        AddRow(layout, ref row, string.Empty, actionPanel);

        group.Controls.Add(layout);
        return group;
    }

    private Control CreateBackupGroup()
    {
        var group = new GroupBox
        {
            Text = "Lokale Sicherungen",
            Dock = DockStyle.Fill,
            Padding = new Padding(10),
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        layout.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(1150, 0),
            Text =
                "Ein Backup enthält einen konsistenten SQLite-Snapshot, das unveränderliche Dokumentenarchiv und die Konfiguration; Logs optional. " +
                "Jede Nutzdatei wird im Manifest mit SHA-256 erfasst. Das ZIP selbst ist in Milestone 11 nicht verschlüsselt und muss auf einem geschützten Datenträger liegen. " +
                "Eine Wiederherstellung während des laufenden Programms ist bewusst nicht vorgesehen.",
            Margin = new Padding(0, 0, 0, 8),
        }, 0, 0);

        var toolbar = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
        toolbar.Controls.Add(_createBackupButton);
        toolbar.Controls.Add(_refreshBackupsButton);
        toolbar.Controls.Add(_verifyBackupButton);
        toolbar.Controls.Add(_openBackupFolderButton);
        toolbar.Controls.Add(_backupStatusLabel);
        layout.Controls.Add(toolbar, 0, 1);
        layout.Controls.Add(_backupGrid, 0, 2);
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Backup-Verzeichnis: " + _paths.BackupDirectory,
            Margin = new Padding(0, 6, 0, 0),
        }, 0, 3);

        group.Controls.Add(layout);
        return group;
    }

    private Control CreateRetentionPanel()
    {
        var panel = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        panel.Controls.Add(_retentionNumeric);
        panel.Controls.Add(new Label { AutoSize = true, Text = "ZIP-Dateien behalten", Padding = new Padding(4, 4, 0, 0) });
        return panel;
    }

    private static Label CreatePathLabel(string value)
        => new()
        {
            AutoSize = true,
            MaximumSize = new Size(900, 0),
            Text = value,
        };

    private static void AddRow(TableLayoutPanel layout, ref int row, string label, Control value)
    {
        if (layout.RowCount <= row)
        {
            layout.RowCount = row + 1;
        }

        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Text = label,
            Padding = new Padding(0, 5, 12, 0),
            Margin = new Padding(0, 0, 0, 6),
        }, 0, row);
        value.Margin = new Padding(0, 0, 0, 6);
        layout.Controls.Add(value, 1, row);
        row++;
    }

    private void WireEvents()
    {
        _saveSettingsButton.Click += async (_, _) => await SaveSettingsAsync();
        _createBackupButton.Click += async (_, _) => await CreateBackupAsync();
        _refreshBackupsButton.Click += async (_, _) => await RefreshBackupsAsync();
        _verifyBackupButton.Click += async (_, _) => await VerifySelectedBackupAsync();
        _openBackupFolderButton.Click += (_, _) => OpenBackupFolder();
    }

    private void LoadCurrentSettings()
    {
        var current = _settingsService.GetCurrent();
        _environmentTextBox.Text = current.EnvironmentName;
        _singleInstanceCheckBox.Checked = current.SingleInstance;
        _minimumLogLevelComboBox.SelectedItem = current.MinimumLogLevel;
        _includeLogsCheckBox.Checked = current.IncludeLogsInBackup;
        _retentionNumeric.Value = Math.Clamp(current.BackupRetentionCount, 1, 1000);
    }

    private async Task SaveSettingsAsync()
    {
        try
        {
            SetBusy(true);
            _settingsStatusLabel.Text = "Einstellungen werden gespeichert …";
            var update = ReadSettingsFromControls();
            await _settingsService.SaveAsync(update, _lifetime.Token);
            _settingsStatusLabel.Text = "Gespeichert – Neustart erforderlich.";
            _notifications.ShowInformation(
                "Einstellungen gespeichert",
                "Die Einstellungen wurden benutzerspezifisch gespeichert. Startup-bezogene Änderungen gelten nach dem nächsten Programmstart.");
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Saving user settings failed.");
            _notifications.ShowError("Einstellungen", "Die Einstellungen konnten nicht gespeichert werden. Details wurden protokolliert.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task CreateBackupAsync()
    {
        try
        {
            SetBusy(true);
            _backupStatusLabel.Text = "Backup wird erstellt …";
            var creationOptions = new BackupCreationOptions(
                _includeLogsCheckBox.Checked,
                decimal.ToInt32(_retentionNumeric.Value));
            var result = await _backupService.CreateBackupAsync(creationOptions, _lifetime.Token);

            _backupStatusLabel.Text = $"Erstellt: {result.Archive.FileName}";
            await RefreshBackupsAsync();
            _notifications.ShowInformation(
                "Backup erstellt",
                $"Backup erfolgreich erstellt.\n\nDatei: {result.Archive.FileName}\nNutzdateien: {result.IncludedFileCount}\nAufbewahrung bereinigt: {result.DeletedByRetention}");
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Operational backup creation failed.");
            _notifications.ShowError("Backup", "Das Backup konnte nicht erstellt werden. Details wurden protokolliert.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task RefreshBackupsAsync()
    {
        try
        {
            var backups = await _backupService.GetBackupsAsync(_lifetime.Token);
            _backupGrid.DataSource = backups
                .Select(item => new BackupGridRow(
                    item.FileName,
                    item.FullPath,
                    item.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm:ss 'UTC'"),
                    FormatBytes(item.FileSizeBytes)))
                .ToList();
            _backupStatusLabel.Text = $"{backups.Count} Backup(s) vorhanden";
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Backup list refresh failed.");
            _notifications.ShowError("Backups", "Die Backup-Liste konnte nicht geladen werden. Details wurden protokolliert.");
        }
    }

    private async Task VerifySelectedBackupAsync()
    {
        var selected = GetSelectedBackup();
        if (selected is null)
        {
            _notifications.ShowInformation("Backup prüfen", "Bitte zuerst ein Backup in der Liste auswählen.");
            return;
        }

        try
        {
            SetBusy(true);
            _backupStatusLabel.Text = "Backup wird vollständig geprüft …";
            var result = await _backupService.VerifyBackupAsync(selected.FullPath, _lifetime.Token);
            if (result.IsValid)
            {
                _backupStatusLabel.Text = $"Gültig: {selected.FileName}";
                _notifications.ShowInformation(
                    "Backup gültig",
                    $"Manifest und SHA-256-Prüfung waren erfolgreich.\nVerifizierte Nutzdateien: {result.VerifiedFileCount}");
            }
            else
            {
                _backupStatusLabel.Text = $"FEHLER: {selected.FileName}";
                _notifications.ShowError(
                    "Backup ungültig",
                    "Die Sicherung hat die Integritätsprüfung nicht bestanden:\n\n" + string.Join(Environment.NewLine, result.Errors.Take(8)));
            }
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Backup verification failed for {BackupPath}.", selected.FullPath);
            _notifications.ShowError("Backup prüfen", "Das Backup konnte nicht geprüft werden. Details wurden protokolliert.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private BackupGridRow? GetSelectedBackup()
    {
        if (_backupGrid.SelectedRows.Count == 0)
        {
            return null;
        }

        return _backupGrid.SelectedRows[0].DataBoundItem as BackupGridRow;
    }

    private UserSettingsUpdate ReadSettingsFromControls()
    {
        if (_minimumLogLevelComboBox.SelectedItem is not Microsoft.Extensions.Logging.LogLevel logLevel)
        {
            throw new InvalidOperationException("Bitte ein gültiges Log-Level auswählen.");
        }

        return new UserSettingsUpdate(
            _environmentTextBox.Text,
            _singleInstanceCheckBox.Checked,
            logLevel,
            _includeLogsCheckBox.Checked,
            decimal.ToInt32(_retentionNumeric.Value));
    }

    private void OpenBackupFolder()
    {
        try
        {
            Directory.CreateDirectory(_paths.BackupDirectory);
            Process.Start(new ProcessStartInfo
            {
                FileName = _paths.BackupDirectory,
                UseShellExecute = true,
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Opening backup directory failed.");
            _notifications.ShowError("Backup-Ordner", "Der Backup-Ordner konnte nicht geöffnet werden.");
        }
    }

    private void SetBusy(bool busy)
    {
        _saveSettingsButton.Enabled = !busy;
        _createBackupButton.Enabled = !busy;
        _refreshBackupsButton.Enabled = !busy;
        _verifyBackupButton.Enabled = !busy;
    }

    private static DataGridView CreateReadOnlyGrid()
        => new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
        };

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KiB", "MiB", "GiB", "TiB"];
        var value = (double)bytes;
        var unit = 0;
        while (value >= 1024d && unit < units.Length - 1)
        {
            value /= 1024d;
            unit++;
        }

        return $"{value:0.##} {units[unit]}";
    }

    private sealed record BackupGridRow(
        string FileName,
        string FullPath,
        string CreatedAtUtc,
        string SizeText);
}
