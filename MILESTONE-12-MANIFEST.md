# SASD Finance Control – Milestone 12 Manifest

## Basis

- Vorgänger: Milestone 11 – Einstellungen & verifizierte Backups.
- Milestone 12 ergänzt SQLite **Migration 9**.
- Das Paket ist ein Overlay und wird direkt auf einen vollständig eingespielten Milestone-11-Stand angewendet.

## Inhalt

- operatives Asset- und Betriebsmittelregister
- stabile Assetnummern `AST-000001`, `AST-000002`, …
- Hersteller, Modell, Seriennummer und internes Inventarkennzeichen
- Standort und Verantwortlichkeit
- Lebenszyklusstatus von geplant bis entsorgt/verloren
- optionales Anschaffungsdatum, operativer Netto-Anschaffungswert und Garantieende
- optionale unveränderliche Herkunft aus einer M9-Bestellposition mit `asset_candidate = 1`
- mehrere Assets aus derselben Bestellposition bewusst zulässig
- case-insensitive Eindeutigkeit des Inventarkennzeichens
- Schutz von Asset-Identität und Bestellherkunft auf SQLite-Ebene
- inhaltlicher Schutz referenzierter Bestellpositionen bei weiterhin erlaubter reiner Positionsumsortierung
- eigener Top-Level-Navigationspunkt `Assets`
- Domain-, Application-, Infrastructure- und Navigationstests
- keine steuerliche Abschreibung oder Buchwertberechnung

## Overlay-Diff

**26 Overlay-Dateien: 16 neu, 10 geändert, 0 gelöscht.**

### Neue Dateien

- `APPLY-MILESTONE-12.md`
- `MILESTONE-12-MANIFEST.md`
- `docs/architecture/MILESTONE-12-IMPLEMENTATION.md`
- `docs/data-model/MILESTONE-12-SQLITE-SCHEMA.md`
- `src/Sasd.FinanceControl.App/Views/Assets/AssetEditDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Assets/AssetManagementView.cs`
- `src/Sasd.FinanceControl.App/Views/Assets/PurchaseOrderAssetSourceDialog.cs`
- `src/Sasd.FinanceControl.Application/Assets/AssetModels.cs`
- `src/Sasd.FinanceControl.Application/Assets/AssetService.cs`
- `src/Sasd.FinanceControl.Application/Assets/IAssetRepository.cs`
- `src/Sasd.FinanceControl.Domain/Entities/Asset.cs`
- `src/Sasd.FinanceControl.Domain/Entities/AssetStatus.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteAssetRepository.cs`
- `tests/Sasd.FinanceControl.Application.Tests/AssetServiceTests.cs`
- `tests/Sasd.FinanceControl.Domain.Tests/AssetTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/SqliteAssetPersistenceTests.cs`

### Geänderte Dateien

- `README.md`
- `docs/roadmap/060_Roadmap.md`
- `src/Sasd.FinanceControl.App/Forms/MainForm.cs`
- `src/Sasd.FinanceControl.App/Presentation/NavigationCatalog.cs`
- `src/Sasd.FinanceControl.App/Presentation/NavigationTarget.cs`
- `src/Sasd.FinanceControl.App/Program.cs`
- `src/Sasd.FinanceControl.App/Views/DashboardView.cs`
- `src/Sasd.FinanceControl.App/Views/PageViewFactory.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Migrations/MigrationCatalog.cs`
- `tests/Sasd.FinanceControl.App.Tests/NavigationCatalogTests.cs`

## Statische Prüfung

- 12 Projektdateien vorhanden; alle `ProjectReference`-Ziele existieren.
- Projekt-/MSBuild-XML und JSON-Konfiguration parsebar.
- 211 C#-Dateien im rekonstruierten Gesamtstand vorhanden.
- Migrationen 1–9 sequenziell gegen SQLite ausgeführt.
- `PRAGMA integrity_check`: `ok`.
- Praktisch gegen SQLite geprüft: doppeltes Inventarkennzeichen blockiert, Asset-DELETE blockiert, reine Positionsumsortierung der Herkunft erlaubt, inhaltliche Herkunftsänderung blockiert und Änderungen an Herkunfts-Bestelldatum blockiert.

## Verbindliche Compilerprüfung

In der Erzeugungsumgebung steht kein .NET SDK zur Verfügung. Deshalb erfolgt die verbindliche Windows-Prüfung mit:

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Ziel: **0 Warnungen, 0 Fehler, alle Tests grün.**
