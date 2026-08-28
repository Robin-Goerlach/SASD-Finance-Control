# SASD Finance Control – Milestone 13 Hardening 1 Manifest

## Basis und Charakter

- Referenzbasis: bestätigter Commit `d253f79` (Milestone 12 Buildfix 1).
- Enthält Milestone 13 vollständig und ergänzt technische Härtung.
- Kein neuer fachlicher Milestone und keine neue SQLite-Migration.
- Höchste Schema-Version bleibt **9**.

## Kombiniertes Overlay-Diff gegen `d253f79`

**28 Dateien: 16 neu, 12 geändert, 0 gelöscht.**

Das Paket enthält Milestone 13 vollständig. Dadurch muss kein bereits
ausgeliefertes, aber noch nicht bestätigtes M13-Paket vorausgesetzt werden.

## Behobene bzw. gehärtete Punkte

### 1. Regression „zweiter Datensatz überschreibt ersten“

Der bereits vorhandene `EditorSession`-Mechanismus bleibt die autoritative
Create/Edit-Zustandsquelle. Zusätzlich enthält das Paket einen expliziten
Regressionstest, der die ursprüngliche Ereignisreihenfolge nachstellt:

1. bestehende Zeile wird selektiert,
2. asynchroner Selection-Load läuft noch,
3. Benutzer wählt `Neu`,
4. alter Load beendet sich verspätet,
5. der nächste Save muss weiterhin `INSERT` und nicht `UPDATE` bedeuten.

### 2. Wiederverwendbares Async-UI-Muster

Neu ist `AsyncRequestGate` als kleine, UI-unabhängige Präsentationskomponente.
Jeder neue Request:

- erhält eine monoton steigende Generation,
- cancelt den vorherigen Request,
- darf sein Ergebnis nur anwenden, wenn seine Generation noch aktuell ist.

Damit wird das Muster `latest request wins` ausdrücklich im Code verankert.

### 3. AssetManagementView

Die stark komprimierte M12-Ansicht wurde lesbar neu strukturiert und gegen
überlappende asynchrone Listen- und Detailabfragen abgesichert. Listen- und
Detailabfragen besitzen getrennte Gates, damit ein alter Detail-Load niemals ein
neu ausgewähltes Asset überschreiben kann.

### 4. Lieferanten- und Vertragsauswahl

Die bereits vorhandene `EditorSession`-Generation wird um echte Cancellation der
veralteten Selection-Loads ergänzt. `Neu` cancelt einen noch laufenden alten
Selection-Request ausdrücklich, bevor die Create-Session beginnt.

### 5. CI-Warnungsbarriere

GitHub Actions baut jetzt in Release-Konfiguration mit `-warnaserror`. Damit wird
verhindert, dass neue Compilerwarnungen still in `main` einziehen. Die globale
Projektoption `TreatWarningsAsErrors` bleibt vorerst unverändert, damit lokale
Entwicklungs-/Restore-Sonderfälle nicht unnötig blockiert werden.

## Neue Hardening-Dateien

- `APPLY-MILESTONE-13-HARDENING-1.md`
- `MILESTONE-13-HARDENING-1-MANIFEST.md`
- `docs/architecture/MILESTONE-13-HARDENING-1.md`
- `src/Sasd.FinanceControl.App/Presentation/AsyncRequestGate.cs`
- `tests/Sasd.FinanceControl.App.Tests/AsyncRequestGateTests.cs`
- `tests/Sasd.FinanceControl.App.Tests/EditorSessionRaceRegressionTests.cs`

## Zusätzlich geänderte Hardening-Dateien

- `.github/workflows/dotnet.yml`
- `README.md`
- `src/Sasd.FinanceControl.App/Views/Assets/AssetManagementView.cs`
- `src/Sasd.FinanceControl.App/Views/MasterData/SupplierMasterDataView.cs`
- `src/Sasd.FinanceControl.App/Views/Contracts/ContractManagementView.cs`

Die ursprünglichen Milestone-13-Dateien sind ebenfalls vollständig im Overlay
enthalten, damit das Paket direkt auf `d253f79` angewendet werden kann.

## Noch bewusst offen

Die Review-Punkte mit größerer Persistenz-/Schemawirkung werden **nicht** halb in
dieses Hot-Hardening hineingezogen, sondern als nächster technischer Block geplant:

- Pending/Recovery-Modell für Dokumentarchiv + Datenbankeintrag,
- Checksums für veröffentlichte SQLite-Migrationen,
- präziseres SQLite-Constraint-Exception-Mapping,
- Such-/Pagination-/N+1-Härtung,
- fachliche Entscheidung zur Lückenfreiheit laufender Nummern.

Damit bleibt dieses Paket klein genug, um die aktuell kritischste Fehlerklasse
gezielt und überprüfbar zu schließen.

## Verbindliche Prüfung

In der Paketierungsumgebung steht kein .NET SDK zur Verfügung. Der Windows-Lauf
bleibt daher verbindlich:

```bat
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Ziel: **0 Warnungen, 0 Fehler, alle Tests grün.**
