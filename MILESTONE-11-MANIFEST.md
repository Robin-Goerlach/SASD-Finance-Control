# SASD Finance Control – Milestone 11 Manifest

## Basis

- Vorgänger: Milestone 10 inklusive der konsolidierten Milestone-9-Bestellfunktionen
- Referenz-Commit laut erfolgreich abgeschlossenem Benutzerlauf: `e0a583f`
- Milestone 11 führt keine neue SQLite-Migration ein; Schema bleibt Migration 1–8.

## Inhalt

- produktive WinForms-Seite `Einstellungen`
- per-user `appsettings.User.json` mit sicherer Konfigurationspräzedenz
- konfigurierbare Backup-Aufbewahrung und optionale Log-Sicherung
- konsistenter SQLite-Snapshot über SQLite Online Backup API
- `PRAGMA integrity_check` des Snapshots
- ZIP-Backup von Datenbank, Dokumentarchiv, Konfiguration und optional Logs
- `manifest.json` mit Länge und SHA-256 pro Nutzdatei
- vollständige Backup-Verifikation aus der Anwendung
- `.partial`-Publikationsverfahren und Retention erst nach erfolgreicher Selbstprüfung
- kein In-App-Restore und keine Backup-Verschlüsselung in diesem Milestone

## Overlay-Diff

- Neu vor Manifest: 10 Dateien
- Geändert: 12 Dateien
- Gelöscht: 0 Dateien
- Mit diesem Manifest: 23 Overlay-Dateien (11 neu, 12 geändert)

### Neue Dateien

- `APPLY-MILESTONE-11.md`
- `docs/architecture/MILESTONE-11-IMPLEMENTATION.md`
- `docs/data-model/MILESTONE-11-SQLITE-SCHEMA.md`
- `src/Sasd.FinanceControl.App/Configuration/UserSettingsService.cs`
- `src/Sasd.FinanceControl.App/Views/Settings/SettingsView.cs`
- `src/Sasd.FinanceControl.Application/Operations/IOperationalBackupService.cs`
- `src/Sasd.FinanceControl.Application/Operations/OperationalBackupModels.cs`
- `src/Sasd.FinanceControl.Infrastructure/Operations/ZipOperationalBackupService.cs`
- `tests/Sasd.FinanceControl.Application.Tests/OperationalBackupModelsTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/ZipOperationalBackupServiceTests.cs`
- `MILESTONE-11-MANIFEST.md`

### Geänderte Dateien

- `README.md`
- `docs/roadmap/060_Roadmap.md`
- `src/Sasd.FinanceControl.App/Configuration/ApplicationPaths.cs`
- `src/Sasd.FinanceControl.App/Configuration/ConfigurationLoader.cs`
- `src/Sasd.FinanceControl.App/Configuration/FinanceControlOptions.cs`
- `src/Sasd.FinanceControl.App/Forms/MainForm.cs`
- `src/Sasd.FinanceControl.App/Presentation/NavigationCatalog.cs`
- `src/Sasd.FinanceControl.App/Program.cs`
- `src/Sasd.FinanceControl.App/Views/DashboardView.cs`
- `src/Sasd.FinanceControl.App/Views/PageViewFactory.cs`
- `src/Sasd.FinanceControl.App/appsettings.json`
- `tests/Sasd.FinanceControl.App.Tests/NavigationCatalogTests.cs`

## Statische Prüfung

- 12 Projektdateien vorhanden; alle `ProjectReference`-Ziele existieren.
- Projekt-/MSBuild-XML und JSON-Konfiguration parsebar.
- 199 C#-Dateien strukturell auf Kommentare, Strings und Klammerung geprüft.
- Migrationen 1–8 sequenziell gegen SQLite ausgeführt.
- `PRAGMA integrity_check` nach allen Migrationen: `ok`.
- Milestone 11 führt keine Migration 9 ein; die höchste Schema-Version bleibt 8.

## Verbindliche Compilerprüfung

Die Ausführungsumgebung enthält kein .NET SDK. Daher muss der Windows-Referenzlauf erfolgen:

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Ziel: 0 Warnungen, 0 Fehler, alle Tests grün.

## Manueller Schwerpunkt

Nach grünem Build insbesondere `Einstellungen` öffnen, ein Backup erzeugen, dieses über die UI verifizieren und die Persistenz einer Einstellung nach Neustart prüfen.
