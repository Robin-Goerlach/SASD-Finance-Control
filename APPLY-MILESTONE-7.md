# SASD Finance Control – Milestone 7 anwenden

## Voraussetzung

Dieses Overlay ist für den vom Anwender erfolgreich gebauten, getesteten und nach GitHub gepushten **Milestone-6-Stand** (`fef4a09`) vorgesehen.

Bestätigter Ausgangsstand:

- Release-Build: **0 Warnungen / 0 Fehler**
- App Tests: 13/13 grün
- Domain Tests: 35/35 grün
- Import Tests: 4/4 grün
- Application Tests: 15/15 grün
- Infrastructure Tests: 22/22 grün
- Architecture Tests: 5/5 grün
- der zuvor gemeldete globale WinForms-Fehlerdialog beim Öffnen von Lieferanten/Kategorien/Banking ist beseitigt

Vor dem Einspielen sollte der Arbeitsbaum sauber bzw. gesichert sein.

## Einspielen

Das ZIP im Root des bestehenden Repositorys entpacken und vorhandene Dateien überschreiben.

## Build und Tests

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Ziel:

```text
Build succeeded.
0 Warning(s)
0 Error(s)
```

und alle Tests grün.

## Smoke-Test A – zweites Objekt darf das erste nicht überschreiben

Dieser Test ist wichtig, weil vor Milestone 7 ein wiederkehrender UI-State-Fehler gemeldet wurde.

1. **Lieferanten** öffnen.
2. `Sparkasse Darmstadt` anlegen und speichern.
3. **Neu** klicken.
4. `Telekom Deutschland GmbH` anlegen und speichern.
5. Prüfen: beide Lieferanten sind vorhanden und haben unterschiedliche SASD-Lieferantennummern.
6. Anwendung neu starten und erneut prüfen.
7. Dasselbe Grundmuster mit zwei **Kategorien** prüfen.
8. Dasselbe Grundmuster mit zwei **Bankkonten** prüfen, sofern zwei Test-IBANs verfügbar sind.
9. Dasselbe Grundmuster mit zwei **Verträgen** prüfen.

Die Save-Entscheidung basiert ab Milestone 7 auf einem expliziten `EditorMode` und nicht mehr auf der flüchtigen DataGridView-Auswahl.

## Smoke-Test B – Kontoauszug manuell erfassen

1. Ein aktives Bankkonto auswählen.
2. **Banking** öffnen.
3. **Manuell erfassen …** anklicken.
4. Auszugsnummer und Zeitraum erfassen.
5. Optional Anfangs- und Endsaldo erfassen.
6. Mindestens zwei Buchungen eingeben, z. B. eine Soll- und eine Haben-Buchung.
7. **Abschließen** wählen.
8. Prüfen:
   - Kontoauszug erscheint im Tab **Kontoauszüge** mit Herkunft `Manuell`.
   - Buchungen erscheinen im Tab **Umsätze**.
   - die erzeugte CSV-Nachweisdatei wurde über das Dokumentenarchiv archiviert.
9. Anwendung neu starten und Bestand erneut prüfen.
10. Wenn Anfangs- und Endsaldo angegeben werden, absichtlich einen falschen Endsaldo testen. Der Abschluss muss abgelehnt werden, wenn `Anfangssaldo + Buchungen != Endsaldo`.

Wichtig: Manuelle Daten sind nur bis zum Abschluss editierbar. Nach dem Abschluss werden sie über denselben unveränderlichen Banking-Pfad wie importierte Daten persistiert.

## Smoke-Test C – Eingangsrechnung

1. Einen aktiven Lieferanten auswählen bzw. anlegen.
2. **Rechnungen** öffnen.
3. **Neu** wählen.
4. Lieferanten-Rechnungsnummer, Rechnungsdatum und optional Fälligkeit/Leistungszeitraum erfassen.
5. Mindestens zwei Rechnungspositionen anlegen.
6. Netto-, Steuer- und Bruttosumme kontrollieren.
7. Rechnung speichern und die automatisch vergebene Nummer `INV-000001` bzw. Folgerechnung prüfen.
8. Rechnung erneut öffnen, eine Position bearbeiten und speichern.
9. Bei einer Rechnung mit mindestens drei Positionen die mittlere Position entfernen und speichern; die übrigen Positionen müssen sauber neu nummeriert werden.
10. Im Dokumentenarchiv einen Testbeleg importieren und mit der Rechnung verknüpfen.
11. Anwendung neu starten; Rechnung, Positionen und Dokumentverknüpfung müssen erhalten bleiben.
12. Versuchen, für denselben Lieferanten dieselbe externe Rechnungsnummer ein zweites Mal anzulegen; dies muss abgewiesen werden.

## Wichtige Semantik

- Banktransaktionen bleiben der Single Point of Truth für tatsächlich geflossenes Geld.
- Eine Rechnung besitzt in Milestone 7 **keinen manuellen Bezahlt-Schalter**.
- Rechnungsstatus und Zahlungsstatus sind getrennte Konzepte.
- Die spätere Zahlung Rechnung ↔ Banktransaktion folgt in Milestone 8.
- Rechnungspositionen besitzen bereits stabile GUIDs, damit Projekt-/Kostenstellen-Allokationen in Milestone 8 auf belastbare IDs zeigen können.
- Dokumentlinks erzeugen keine Kopie des Archivdokuments.
