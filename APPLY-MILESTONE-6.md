# SASD Finance Control – Milestone 6 anwenden

## Voraussetzung

Dieses Overlay ist für den vom Anwender erfolgreich gebauten, getesteten und nach GitHub gepushten **Milestone-5-Stand** vorgesehen.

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

## Manueller Smoke-Test – zuerst Laufzeitfix

Der Anwender hatte vor Milestone 6 gemeldet, dass beim Öffnen von **Lieferanten**, **Kategorien** und **Banking** der globale Fehlerdialog erschien.

Bitte deshalb zuerst prüfen:

1. Anwendung starten.
2. **Lieferanten** öffnen.
3. **Kategorien** öffnen.
4. **Banking** öffnen.
5. Prüfen, dass keine Meldung `Es ist ein unerwarteter Fehler aufgetreten` mehr erscheint.

Falls sie doch erscheint, bitte die aktuelle JSONL-Logdatei aus dem im Statusbalken angezeigten Log-Verzeichnis mitsenden.

## Manueller Smoke-Test – Verträge

1. Mindestens einen aktiven Lieferanten anlegen.
2. **Verträge & Abos** öffnen.
3. **Neu** wählen.
4. Lieferant auswählen.
5. Beispiel erfassen:
   - Titel: `Managed Server`
   - Typ: `Hosting`
   - Status: `Aktiv`
   - Beginn: aktuelles Datum
   - automatische Verlängerung: an
   - Verlängerung: `12` Monate
   - Betrag: `49,90`
   - Währung: `EUR`
   - Rhythmus: `Monatlich`
   - erste Zahlung: aktuelles Datum
6. Speichern.
7. Prüfen, dass eine Nummer `CON-000001` vergeben wurde.
8. Tab **Erwartete Zahlungen** öffnen und Vorschau prüfen.
9. Anwendung schließen und erneut starten; Vertrag muss erhalten bleiben.
10. Vertrag auf `Gekündigt` setzen und optional Ende/Kündigungsfrist erfassen.
11. Unter **Dokumente** im Archiv ein Testdokument importieren.
12. Beim Vertrag im Tab **Dokumente** dieses Archivdokument verknüpfen.
13. Vertrag erneut öffnen; die Verknüpfung muss erhalten bleiben.

## Wichtige Semantik

- erwartete Zahlungen sind Prognosen, keine Bankbewegungen
- Banktransaktionen bleiben unverändert
- Verträge werden beendet, nicht gelöscht
- neue Verträge benötigen aktive Lieferanten
- historische Verträge dürfen ihren später deaktivierten Lieferanten behalten
- Dokumentlinks kopieren oder verändern keine Archivdateien
