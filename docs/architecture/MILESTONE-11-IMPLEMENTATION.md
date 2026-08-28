# Milestone 11 – Einstellungen und verifizierte Backups

## Ziel

Milestone 11 macht den bisher sichtbaren Navigationspunkt **Einstellungen** produktiv und schließt eine wichtige betriebliche Lücke: SASD Finance Control kann seinen lokalen Datenbestand nun während des laufenden Betriebs konsistent sichern und die erzeugten Sicherungen kryptographisch prüfen.

Der Milestone ist bewusst konservativ. Er führt keine Online-Dienste, keine Bankzugangsdaten und keine automatische Cloud-Synchronisation ein.

## Funktionsumfang

### Benutzerspezifische Betriebseinstellungen

Folgende nicht sensitiven Werte können über die Oberfläche gepflegt werden:

- Umgebungsbezeichnung
- Single-Instance-Verhalten
- minimales Log-Level
- Logs in Backups ein-/ausschließen
- Anzahl lokal aufzubewahrender Backup-ZIP-Dateien

Die Werte werden atomar in

`%LOCALAPPDATA%\SASD\FinanceControl\appsettings.User.json`

geschrieben. Änderungen, die den Startvorgang betreffen, gelten bewusst erst nach einem Neustart.

Die Konfigurationsreihenfolge lautet:

1. `appsettings.json`
2. `appsettings.Local.json`
3. `appsettings.User.json`
4. Umgebungsvariablen `SASD_FINANCECONTROL_*`

Spätere Quellen überschreiben frühere Quellen.

### Datenpfade

Die Einstellungsseite zeigt die tatsächlich aufgelösten Pfade für:

- DataRoot
- SQLite-Datenbank
- Backup-Verzeichnis
- per-user Konfiguration

`DataRoot` kann in Milestone 11 **nicht** über die Oberfläche verschoben werden. Ein Pfadwechsel ohne kontrollierte Migration könnte Datenbestand und Dokumentenarchiv auseinanderreißen. Eine spätere Migration muss deshalb als eigener, transaktional abgesicherter Vorgang implementiert werden.

## Backup-Architektur

### Kein Kopieren der live SQLite-Datei

Die Anwendung verwendet SQLite im WAL-Modus. Deshalb wäre ein einfaches `File.Copy(finance-control.db)` während des Betriebs fachlich unsicher.

Milestone 11 nutzt stattdessen die SQLite Online Backup API über `Microsoft.Data.Sqlite.SqliteConnection.BackupDatabase`. Dadurch entsteht ein konsistenter Punkt-in-Zeit-Snapshot.

Der Snapshot wird vor der Archivierung mit

`PRAGMA integrity_check`

geprüft. Nur bei Ergebnis `ok` wird der Sicherungsvorgang fortgesetzt.

### Inhalt des ZIP-Backups

Ein Backup enthält:

- `database/finance-control.db` – konsistenter SQLite-Snapshot
- `documents/**` – verwaltetes unveränderliches Dokumentenarchiv
- `configuration/appsettings.json`
- `configuration/appsettings.User.json` – im Backup entspricht dieser Eintrag der effektiven per-user Konfiguration, sofern vorhanden
- optional `logs/**`
- `manifest.json`

Die absolute Quellverzeichnisstruktur des Benutzerprofils wird nicht in ZIP-Pfade übernommen.

### Manifest und SHA-256

Jede Nutzdatei erhält im Manifest:

- relativen Archivpfad
- Byte-Länge
- SHA-256

Beim Prüfen eines Backups werden alle Manifest-Einträge erneut gelesen und gehasht. Zusätzlich wird erkannt, wenn

- ein erwarteter Eintrag fehlt,
- ein unbekannter Eintrag vorhanden ist,
- die Länge abweicht,
- der SHA-256 nicht stimmt,
- das Manifest fehlt/mehrfach vorhanden/ungültig ist.

Das Manifest hasht sich absichtlich nicht selbst. Die Nutzdatenintegrität bleibt dadurch eindeutig und ohne rekursive Hash-Definition prüfbar.

## Sichere Veröffentlichung

Während der Erstellung trägt das Archiv die Endung `.partial`. Erst wenn Datenbank-Snapshot, Nutzdateien und Manifest vollständig geschrieben wurden, wird die Datei auf `.zip` umbenannt.

Ein abgebrochener Sicherungsvorgang erscheint daher nicht als reguläres Backup. Nach dem Umbenennen wird das erzeugte ZIP einmal vollständig gegen sein eigenes Manifest zurückgelesen. Erst danach darf die Retention ältere Sicherungen entfernen.

## Aufbewahrung

Die Retention wird ausschließlich **nach** erfolgreicher Veröffentlichung eines neuen Backups angewendet. Das gerade erzeugte Backup wird explizit vor Löschung geschützt.

Zulässiger Bereich: 1 bis 1000 ZIP-Dateien.

Fehler beim Löschen einer alten Sicherung werden protokolliert, machen das bereits erfolgreich erzeugte neue Backup aber nicht ungültig.

## Bewusste Grenzen

Milestone 11 implementiert noch nicht:

- Wiederherstellung während des laufenden Programms
- automatischen Restore
- Cloud-/NAS-Upload
- Backup-Verschlüsselung (bis dahin muss das Backup-Verzeichnis durch Betriebssystem-/Datenträgerschutz abgesichert werden)
- Passwort-/Secret-Verwaltung
- vollständiges fachliches Audit-Journal
- automatische zeitgesteuerte Backups
- DataRoot-Migrationsassistent

Eine Wiederherstellung ist absichtlich getrennt: Das Überschreiben einer geöffneten SQLite-Datenbank und eines verwendeten Dokumentenarchivs wäre gefährlich. Ein späterer Restore benötigt einen Offline-/Restart-Workflow mit Vorprüfung und Rollback-Strategie.

## Schichten

### Application

`Application.Operations` enthält nur Verträge und Modelle:

- `IOperationalBackupService`
- `OperationalBackupPaths`
- Backup-Optionen und Ergebnisobjekte

### Infrastructure

`ZipOperationalBackupService` implementiert:

- SQLite-Snapshot
- ZIP-Erstellung
- SHA-256-Manifest
- Verifikation
- Retention

### App

Die WinForms-Schicht enthält:

- `UserSettingsService`
- `SettingsView`
- DI-Verdrahtung im Composition Root

Damit kennt die Infrastructure-Schicht weder WinForms noch `ApplicationPaths`.
