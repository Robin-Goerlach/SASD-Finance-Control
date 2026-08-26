# SASD Finance Control – Milestone 7 Manifest

## Basis

Dieses Overlay baut auf dem vom Anwender erfolgreich gebauten, getesteten und nach GitHub gepushten Milestone-6-Stand auf.

- Basis-Commit: `fef4a09`
- Ziel: Milestone 7 – robuste Editorzustände, manuelle Kontoauszüge und Eingangsrechnungen
- .NET-Ziel: .NET 8 / WinForms
- Datenbank: SQLite

## Funktionsumfang

### 1. Create/Edit-State-Fix

- Expliziter `EditorMode` (`None`, `Create`, `Edit`)
- `EditorSession` entkoppelt INSERT/UPDATE von der flüchtigen `DataGridView`-Auswahl
- Generationstoken verwerfen veraltete asynchrone Selection-Ladevorgänge
- Lieferanten, Kategorien, Bankkonten und Verträge auf das neue Muster umgestellt
- Regressionstests für mehrfaches Anlegen / Create-Edit-Wechsel

### 2. Manuelle Kontoauszüge

- Manuelle Erfassung von Auszugsnummer, Zeitraum und optionalen Anfangs-/Endsalden
- Erfassung einzelner Soll-/Haben-Buchungen
- Saldenprüfung vor Abschluss
- Erzeugung einer kanonischen CSV-Nachweisdatei
- Wiederverwendung des vorhandenen CSV-Import-, Dokumentarchiv-, Fingerprint- und Immutable-Banking-Pfads
- Herkunft im Kontoauszug als `Manual` sichtbar

### 3. Eingangsrechnungen

- Interne Rechnungsnummern `INV-xxxxxx`
- Lieferanten- und externe Rechnungsnummer
- Rechnungsdatum, Fälligkeit und Leistungszeitraum
- Status `Draft`, `Open`, `Disputed`, `Cancelled`
- Währung und Notizen
- Mehrere Rechnungspositionen mit stabilen GUIDs
- Menge, Einheit, Netto-Einzelpreis und USt.-Satz
- deterministische Netto-/Steuer-/Bruttoberechnung
- Dokumentverknüpfung Rechnung ↔ Archivdokument
- Vorbereitung der Rechnungspositions-IDs für Projekt-/Kostenstellen-Allokationen in Milestone 8
- kein manueller `Paid`-Schalter; Zahlungsstatus folgt später aus echten Bankzuordnungen

### 4. SQLite Migration 6

Neue Tabellen:

- `invoices`
- `invoice_lines`

Enthalten sind u. a.:

- Foreign Keys
- eindeutige interne Rechnungsnummer
- eindeutige externe Rechnungsnummer je Lieferant (sofern gesetzt)
- Plausibilitäts-Constraints für Fälligkeit und Leistungszeitraum
- DELETE-Schutz für Rechnungen
- Schutz stabiler Identitätsfelder

## Statische Qualitätsprüfung in der Erzeugungsumgebung

Folgende Prüfungen wurden ausgeführt:

- XML-/Projektdateien parsebar
- JSON-Dateien parsebar
- alle `ProjectReference`-Ziele vorhanden
- Projektabhängigkeitsgraph zyklusfrei
- 12 Projekte erkannt
- 147 C#-Dateien mit einer lexikalischen Strukturprüfung auf Kommentare, Strings und Klammerpaare geprüft
- Migrationen 1–6 aus `MigrationCatalog` extrahiert und tatsächlich gegen SQLite ausgeführt
- `PRAGMA integrity_check` = `ok`
- Tabellen `invoices` und `invoice_lines` vorhanden
- Unique-Constraint für Lieferant + externe Rechnungsnummer praktisch geprüft
- DELETE-Schutz für Rechnungen praktisch geprüft

### Wichtige Einschränkung

In der Erzeugungsumgebung ist kein .NET-SDK installiert. Daher wurde **kein echter `dotnet build` oder `dotnet test` ausgeführt**. Der maßgebliche Compiler-/Testlauf erfolgt wie bei den bisherigen Milestones auf der Anwender-Maschine.

## Overlay-Inhalt

Vor Erstellung dieses Manifests wurden gegenüber Milestone 6 erkannt:

- neue Dateien: 23
- geänderte Dateien: 21
- gelöschte Dateien: 0

Das Manifest selbst wird zusätzlich im Overlay ausgeliefert.

### Neue Dateien

- `.gitattributes`
- `APPLY-MILESTONE-7.md`
- `docs/architecture/MILESTONE-7-IMPLEMENTATION.md`
- `docs/data-model/MILESTONE-7-SQLITE-SCHEMA.md`
- `src/Sasd.FinanceControl.App/Presentation/EditorSession.cs`
- `src/Sasd.FinanceControl.App/Views/Banking/ManualBankStatementDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Invoices/InvoiceDocumentSelectionDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Invoices/InvoiceEditDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Invoices/InvoiceLineDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Invoices/InvoiceManagementView.cs`
- `src/Sasd.FinanceControl.Application/Banking/IManualBankStatementSourceWriter.cs`
- `src/Sasd.FinanceControl.Application/Invoices/IInvoiceRepository.cs`
- `src/Sasd.FinanceControl.Application/Invoices/InvoiceModels.cs`
- `src/Sasd.FinanceControl.Application/Invoices/InvoiceService.cs`
- `src/Sasd.FinanceControl.Domain/Entities/Invoice.cs`
- `src/Sasd.FinanceControl.Domain/Entities/InvoiceLine.cs`
- `src/Sasd.FinanceControl.Domain/Entities/InvoiceStatus.cs`
- `src/Sasd.FinanceControl.Import/Banking/ManualBankStatementCsvWriter.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteInvoiceRepository.cs`
- `tests/Sasd.FinanceControl.App.Tests/EditorSessionTests.cs`
- `tests/Sasd.FinanceControl.Application.Tests/InvoiceServiceTests.cs`
- `tests/Sasd.FinanceControl.Domain.Tests/InvoiceTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/SqliteInvoicePersistenceTests.cs`

### Geänderte Dateien

- `README.md`
- `docs/roadmap/060_Roadmap.md`
- `src/Sasd.FinanceControl.App/Presentation/NavigationCatalog.cs`
- `src/Sasd.FinanceControl.App/Program.cs`
- `src/Sasd.FinanceControl.App/Views/Banking/BankStatementImportPreviewDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Banking/BankingView.cs`
- `src/Sasd.FinanceControl.App/Views/Contracts/ContractManagementView.cs`
- `src/Sasd.FinanceControl.App/Views/DashboardView.cs`
- `src/Sasd.FinanceControl.App/Views/MasterData/BankAccountMasterDataView.cs`
- `src/Sasd.FinanceControl.App/Views/MasterData/CategoryMasterDataView.cs`
- `src/Sasd.FinanceControl.App/Views/MasterData/SupplierMasterDataView.cs`
- `src/Sasd.FinanceControl.App/Views/PageViewFactory.cs`
- `src/Sasd.FinanceControl.Application/Banking/BankingModels.cs`
- `src/Sasd.FinanceControl.Application/Banking/BankingService.cs`
- `src/Sasd.FinanceControl.Import/Banking/CsvBankStatementFileImporter.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Migrations/MigrationCatalog.cs`
- `tests/Sasd.FinanceControl.App.Tests/NavigationCatalogTests.cs`
- `tests/Sasd.FinanceControl.Application.Tests/BankingServiceTests.cs`
- `tests/Sasd.FinanceControl.Import.Tests/CsvBankStatementFileImporterTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/SqliteContractPersistenceTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/SqliteMasterDataPersistenceTests.cs`

### Gelöschte Dateien

- keine

## Nach dem Einspielen

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Danach die Smoke-Tests aus `APPLY-MILESTONE-7.md` durchführen.
