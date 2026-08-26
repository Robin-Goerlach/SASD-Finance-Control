# SASD Finance Control – Milestone 6 Manifest

## Basis

Milestone 6 baut auf dem vom Anwender erfolgreich geprüften und anschließend auf `main` gepushten Milestone-5-Stand auf (`bd1495a`).

Bestätigter Ausgangsstand:

- `dotnet clean`: erfolgreich
- `dotnet restore`: erfolgreich
- Release-Build: **0 Warnungen / 0 Fehler**
- Domain Tests: 31/31 grün
- Application Tests: 11/11 grün
- App Tests: 12/12 grün
- Import Tests: 4/4 grün
- Infrastructure Tests: 18/18 grün
- Architecture Tests: 5/5 grün

## Fachlicher Umfang

Milestone 6 implementiert **Verträge und Abonnements**:

- SASD-Vertragsnummern `CON-xxxxxx`
- Lieferantenbezug
- Vertragsstatus und Laufzeit
- Kündigungsfristen
- automatische Verlängerung
- erwarteter Betrag und Währung
- einmalige/monatliche/vierteljährliche/halbjährliche/jährliche Zahlungsrhythmen
- berechnete erwartete Zahlungen
- append-only Verknüpfung von Archivdokumenten mit Verträgen
- Suche, Statusfilter und beendete Verträge

## Wichtige Modellierungsentscheidung

Erwartete Vertragszahlungen werden in Milestone 6 **nicht als vermeintliche Finanztransaktionen persistiert**. Persistiert wird die Vertragsregel; daraus wird eine deterministische Projektion berechnet.

Damit bleibt klar getrennt:

- Vertrag = erwartete Verpflichtung
- Rechnung = späteres Forderungs-/Belegobjekt
- BankTransaction = tatsächlich geflossenes Geld

## Laufzeitkorrektur bestehender Seiten

Der Anwender meldete, dass beim Öffnen von Lieferanten, Kategorien und Banking ein globaler Fehlerdialog erschien.

Die statische Analyse zeigte einen gemeinsamen WinForms-Risikopunkt: `SplitContainer` erhielt bereits während der Konstruktion große `SplitterDistance`-/MinSize-Werte, obwohl der Control noch die kleine Standardgröße besitzt. Das kann `ArgumentOutOfRangeException` auslösen.

Milestone 6 gibt den drei betroffenen SplitContainern vor dieser Validierung eine realistische Konstruktionsgröße:

- `SupplierMasterDataView`
- `CategoryMasterDataView`
- `BankAccountMasterDataView` (wird auch innerhalb Banking erzeugt)

Der praktische Windows-Lauf nach dem Overlay ist die abschließende Verifikation dieses Fixes.

## Datenbank

Neue Migration:

- Version 5 – `Milestone 6 contracts and subscriptions`

Neue Tabelle:

- `contracts`

Neue Indizes:

- `ix_contracts_supplier`
- `ix_contracts_status`
- `ix_contracts_cancellation_deadline`
- `ix_contracts_start_end`

Neue Trigger:

- `trg_contracts_no_delete`
- `trg_contracts_identity`

## Neue Kernkomponenten

Domain:

- `Contract`
- `ContractStatus`
- `ContractPaymentFrequency`
- `ExpectedContractPayment`

Application:

- `IContractRepository`
- `ContractModels`
- `ContractService`

Infrastructure:

- `SqliteContractRepository`
- erweiterte Document-Link-Abfrage nach Business-Target

UI:

- `ContractManagementView`
- `ContractDocumentSelectionDialog`
- Navigation `Verträge & Abos` ist implementiert

## Tests

Neu ergänzt:

- `ContractTests`
- `ContractServiceTests`
- `SqliteContractPersistenceTests`
- zusätzliche Navigationstests
- bestehender In-Memory-Document-Repository-Testdouble an die erweiterte Schnittstelle angepasst

Geprüft werden unter anderem:

- Monatsanker ohne Datumsdrift
- Vertragsende begrenzt die Zahlungsprojektion
- automatische Verlängerung benötigt eine Dauer
- neue Verträge auf inaktive Lieferanten werden abgelehnt
- historische Beziehungen zu später deaktivierten Lieferanten bleiben bearbeitbar
- Decimal-Roundtrip über SQLite
- beendete Verträge sind standardmäßig filterbar
- Vertrag kann nicht gelöscht werden
- Vertragsidentität kann nicht umgeschrieben werden
- Dokumentlinks können anhand eines Vertragsziels wieder aufgelöst werden

## Vor Auslieferung in der Erzeugungsumgebung geprüft

Ein Microsoft .NET SDK steht in der Erzeugungsumgebung nicht zur Verfügung; deshalb wird kein erfundener `dotnet build` behauptet.

Tatsächlich durchgeführt:

- 128 C#-Dateien strukturell auf ausgeglichene Klammern, Strings und Kommentare geprüft
- alle `.csproj`, `.props` und `.targets` als XML geparst
- alle `ProjectReference`-Ziele auf Existenz geprüft
- alle JSON-Dateien geparst
- Migrationen 1–5 aus `MigrationCatalog` extrahiert und mit Python/SQLite in einer temporären Datenbank ausgeführt
- `PRAGMA integrity_check` => `ok`
- gültigen Vertrag praktisch eingefügt
- normale Vertragsänderung praktisch ausgeführt
- Identity-UPDATE-Trigger praktisch geprüft
- DELETE-Trigger praktisch geprüft
- CHECK für automatische Verlängerung praktisch geprüft
- CHECK für `Ended` ohne Enddatum praktisch geprüft
- CHECK für inkonsistente Zahlungsregel praktisch geprüft

Der maßgebliche Compiler-/Testlauf erfolgt anschließend auf der Anwender-Maschine mit .NET 8.

## Overlay-Dateien

Das Milestone-6-Overlay enthält **32** neue oder geänderte Dateien einschließlich dieses Manifests:

- `APPLY-MILESTONE-6.md`
- `MILESTONE-6-MANIFEST.md`
- `README.md`
- `docs/architecture/MILESTONE-6-IMPLEMENTATION.md`
- `docs/data-model/MILESTONE-6-SQLITE-SCHEMA.md`
- `docs/roadmap/060_Roadmap.md`
- `src/Sasd.FinanceControl.App/Forms/MainForm.cs`
- `src/Sasd.FinanceControl.App/Presentation/NavigationCatalog.cs`
- `src/Sasd.FinanceControl.App/Program.cs`
- `src/Sasd.FinanceControl.App/Views/Contracts/ContractDocumentSelectionDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Contracts/ContractManagementView.cs`
- `src/Sasd.FinanceControl.App/Views/DashboardView.cs`
- `src/Sasd.FinanceControl.App/Views/MasterData/BankAccountMasterDataView.cs`
- `src/Sasd.FinanceControl.App/Views/MasterData/CategoryMasterDataView.cs`
- `src/Sasd.FinanceControl.App/Views/MasterData/SupplierMasterDataView.cs`
- `src/Sasd.FinanceControl.App/Views/PageViewFactory.cs`
- `src/Sasd.FinanceControl.Application/Contracts/ContractModels.cs`
- `src/Sasd.FinanceControl.Application/Contracts/ContractService.cs`
- `src/Sasd.FinanceControl.Application/Contracts/IContractRepository.cs`
- `src/Sasd.FinanceControl.Application/Documents/IDocumentRepository.cs`
- `src/Sasd.FinanceControl.Domain/Entities/Contract.cs`
- `src/Sasd.FinanceControl.Domain/Entities/ContractPaymentFrequency.cs`
- `src/Sasd.FinanceControl.Domain/Entities/ContractStatus.cs`
- `src/Sasd.FinanceControl.Domain/Entities/ExpectedContractPayment.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Migrations/MigrationCatalog.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteContractRepository.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteDocumentRepository.cs`
- `tests/Sasd.FinanceControl.App.Tests/NavigationCatalogTests.cs`
- `tests/Sasd.FinanceControl.Application.Tests/ContractServiceTests.cs`
- `tests/Sasd.FinanceControl.Application.Tests/DocumentArchiveServiceTests.cs`
- `tests/Sasd.FinanceControl.Domain.Tests/ContractTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/SqliteContractPersistenceTests.cs`
