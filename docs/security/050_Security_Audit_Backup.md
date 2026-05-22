# Sicherheits-, Audit- und Backupkonzept

## 1. Grundsatz

Finanz- und Vertragsdaten sind sensible Geschäftsdaten. Das System muss daher von Anfang an mit Schutz, Nachvollziehbarkeit und Backupfähigkeit geplant werden.

## 2. Sicherheitsanforderungen V1

- keine Bankzugangsdaten speichern
- keine Passwörter im Klartext speichern
- Originaldokumente mit SHA-256 hashen
- importierte Bankdaten nicht überschreiben
- Änderungen protokollieren
- Backups erzeugen
- lokale Datenverzeichnisse dokumentieren

## 3. Audit

Zu protokollieren sind insbesondere:

- Kontoauszug importiert
- Transaktion zugeordnet
- Lieferant angelegt oder geändert
- Vertrag angelegt oder geändert
- Rechnung angelegt oder geändert
- Dokument importiert
- Backup erstellt

## 4. Backup

Ein Backup soll enthalten:

- SQLite-Datenbank
- Dokumentenverzeichnis
- Konfiguration
- relevante Logs
