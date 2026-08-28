# APPLY – SASD Finance Control Milestone 13 Hardening 1

## Zweck

Dieses Paket ist **kein neuer Funktions-Milestone**. Es konsolidiert Milestone 13 und
härtet die asynchrone WinForms-Zustandsverwaltung, bevor die nächsten fachlichen
Ausbaustufen beginnen.

Das ZIP ist bewusst als vollständiges M13+Hardening-Overlay gebaut. Es kann daher
sowohl

- direkt auf den bestätigten Commit `d253f79` (Milestone 12 Buildfix 1), als auch
- auf einen bereits entpackten, aber noch nicht committeden Milestone-13-Stand

angewendet werden. Vorhandene Dateien überschreiben.

## Installation

ZIP direkt in den Repository-Root entpacken:

```text
C:\Data\Users\Documents\Source\repositories\SASD\NT\_onProgress\SASD-Finance-Control\GitHub
```

## Verbindlicher Build/Test-Lauf

```bat
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Ziel: **0 Warnungen, 0 Fehler, alle Tests grün.**

Danach starten:

```bat
dotnet run --project src\Sasd.FinanceControl.App\Sasd.FinanceControl.App.csproj -c Release
```

## Manueller Regressionstest – Datensatzanlage

Der ursprüngliche Fehler entstand durch ein verspätet fertig werdendes
`SelectionChanged`, das einen bereits gestarteten `Neu`-Vorgang wieder in den
Bearbeitungsmodus zurücksetzen konnte. Bitte deshalb bewusst testen:

1. Lieferant A anlegen und auswählen.
2. Direkt `Neu` wählen.
3. Lieferant B anlegen und speichern.
4. Prüfen, dass A **und** B in der Liste vorhanden sind.
5. Anwendung schließen und neu starten.
6. Prüfen, dass A **und** B weiterhin vorhanden sind.
7. Dasselbe stichprobenartig für Kategorien, Bankkonten und Verträge durchführen.

## Manueller Async-Test – Assets

1. `Assets` öffnen.
2. Mehrere Zeilen schnell hintereinander auswählen.
3. Gleichzeitig Statusfilter bzw. `Ausgesonderte anzeigen` mehrfach ändern.
4. Die Detailanzeige muss am Ende immer zum zuletzt ausgewählten Asset gehören.
5. Eine ältere, langsamere Abfrage darf die neuere Auswahl nicht zurückdrehen.

## Milestone-13-Funktionstest

Der Rechnungspositions-CSV-Import aus Milestone 13 bleibt Bestandteil dieses Pakets.
Zum Smoke-Test kann `docs\samples\invoice-lines-example.csv` verwendet werden.
