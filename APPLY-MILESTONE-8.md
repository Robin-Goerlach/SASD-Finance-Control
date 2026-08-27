# SASD Finance Control – Milestone 8 anwenden

## Basis

Dieses Overlay ist für den erfolgreich gebauten und getesteten Milestone-7-Stand gedacht (GitHub-Commit `12ea777`).

## Inhalt

Milestone 8 ergänzt den Zahlungsabgleich und die Kostenallokation:

- Rechnung ↔ Banktransaktion mit Teilzahlungen und Mehrfachzuordnungen,
- abgeleiteter Zahlungsstatus der Rechnung,
- Vertrag ↔ Banktransaktion,
- Projekte und Kostenstellen als getrennte Stammdaten,
- Rechnungspositions-Allokationen auf Projekt/Kostenstelle,
- Append/Void statt physischem Löschen,
- SQLite-Migration 7,
- eigener WinForms-Bereich „Zahlungsabgleich“,
- Domain-, Application-, Infrastructure- und Navigationstests.

## Anwendung

1. Repository auf dem Milestone-7-Stand sichern/committen.
2. ZIP im Repository-Root entpacken und vorhandene Dateien überschreiben.
3. Danach ausführen:

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

## Erwartung

- Build: `0 Warning(s)`, `0 Error(s)`
- sämtliche Tests grün

Da in der Erstellungsumgebung kein .NET SDK verfügbar ist, ist der Compilerlauf auf deiner Maschine die maßgebliche Endprüfung.

## Manuelle Smoke-Tests

- bestehende Rechnung öffnen und Zahlungsstatus prüfen,
- Banktransaktion anteilig einer Rechnung zuordnen,
- zweite Zahlung derselben Rechnung zuordnen,
- Allokation stornieren und Status erneut prüfen,
- Banktransaktion einem Vertrag zuordnen,
- Projekt und Kostenstelle anlegen,
- Rechnungsposition anteilig auf Projekt/Kostenstelle verteilen,
- Anwendung neu starten und Persistenz prüfen.
