# Milestone 11 – SQLite-Datenmodell

## Keine neue Migration

Milestone 11 führt **keine neue SQLite-Tabelle und keine Migration** ein.

Einstellungen sind Betriebsparameter und werden außerhalb der Geschäftsdatenbank als per-user JSON-Konfiguration gespeichert. Backups sind Dateien im lokalen Backup-Verzeichnis.

Damit bleibt das Geschäftsdatenmodell der Migrationen 1–8 unverändert.

## Warum keine Backup-Tabelle?

Eine Datenbankzeile, die behauptet, ein Backup existiere, wäre keine belastbare Sicherungsinformation: Die ZIP-Datei könnte anschließend verschoben, gelöscht oder beschädigt werden.

Deshalb gilt in Milestone 11:

- die Backup-ZIP-Datei ist das Sicherungsartefakt,
- `manifest.json` beschreibt den Inhalt,
- SHA-256 verifiziert die Nutzdaten,
- die lokale Liste wird direkt aus dem Backup-Verzeichnis erzeugt.

Ein späteres Audit-Journal kann zusätzlich protokollieren, **dass** ein Backup erstellt oder verifiziert wurde. Es darf aber nicht die Integritätsprüfung des eigentlichen Sicherungsartefakts ersetzen.

## Datenbanksnapshot

Für das Backup wird die bestehende Datenbank über SQLite Online Backup in eine temporäre Snapshot-Datei geschrieben. Diese Datei wird mittels `PRAGMA integrity_check` validiert und anschließend ins ZIP aufgenommen.

Die temporäre Datei gehört nicht zum persistenten Schema und wird nach Abschluss gelöscht.
