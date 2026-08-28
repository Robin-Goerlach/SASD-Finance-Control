# APPLY – SASD Finance Control Milestone 11

## Basis

Dieses Overlay setzt den konsistenten Milestone-10-Stand voraus, der Milestone 9 (Bestellungen) und Milestone 10 (Berichte) enthält.

## Installation

ZIP direkt in den Repository-Root entpacken und vorhandene Dateien überschreiben.

Danach prüfen:

```powershell
git status --short
```

Neue Bereiche sollten insbesondere sichtbar sein:

```text
src/Sasd.FinanceControl.Application/Operations/
src/Sasd.FinanceControl.Infrastructure/Operations/
src/Sasd.FinanceControl.App/Views/Settings/
tests/Sasd.FinanceControl.Infrastructure.Tests/ZipOperationalBackupServiceTests.cs
```

## Build und Tests

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Ziel:

- 0 Warnungen
- 0 Fehler
- alle Tests grün

## Manueller Smoke-Test

1. Anwendung starten.
2. `Einstellungen` öffnen – die Seite darf kein Placeholder mehr sein.
3. Umgebung, Log-Level, Single-Instance und Backup-Aufbewahrung prüfen.
4. `Backup jetzt erstellen` ausführen.
5. Backup muss unter `%LOCALAPPDATA%\SASD\FinanceControl\backups` erscheinen (sofern DataRoot nicht überschrieben ist).
6. Sicherung in der Liste auswählen und `Ausgewähltes Backup prüfen` ausführen.
7. Prüfung muss erfolgreich sein.
8. Einstellung ändern und speichern.
9. Anwendung neu starten und prüfen, ob der Wert übernommen wurde.

## Wichtige Grenze

Milestone 11 bietet absichtlich keinen In-App-Restore. Die laufende SQLite-Datenbank oder das Dokumentenarchiv werden niemals durch einen Restore überschrieben.
