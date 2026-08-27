# SASD Finance Control – Milestone 8 Manifest

## Basis

- Milestone 7 / GitHub-Commit `12ea777`

## Fachlicher Umfang

- Rechnungszahlungen mit Teilzahlungen und mehreren Zahlungen pro Rechnung
- Aufteilung einer Banktransaktion auf mehrere Rechnungen
- automatisch abgeleiteter Rechnungs-Zahlungsstatus
- Vertrags-Zahlungsverknüpfungen
- Projekte und Kostenstellen als getrennte Stammdaten
- Netto-Kostenallokation einzelner Rechnungspositionen
- Append/Void-Modell für Korrekturen statt physischem Löschen
- WinForms-Arbeitsbereich „Zahlungsabgleich“
- SQLite-Migration 7 und zugehörige Persistenz
- zusätzliche Tests in Domain, Application, Infrastructure und App

## Statische Prüfung

- 12 `.csproj`-Projekte vorhanden
- 169 C#-Dateien im rekonstruierten Gesamtstand
- alle Projektverweise vorhanden
- Projekt-Abhängigkeitsgraph zyklusfrei
- XML/Projektdateien und JSON parsebar
- SQLite-Migrationen 1–7 gegen SQLite 3.46.1 ausgeführt
- `PRAGMA integrity_check` = `ok`
- kein .NET SDK in der Paketierungsumgebung; echter Build/Test erfolgt auf Zielsystem

## Overlay-Statistik

- Neu: 25 Dateien
- Geändert: 16 Dateien
- Gelöscht: 0 Dateien

### Neue Dateien

- `APPLY-MILESTONE-8.md`
- `docs/architecture/MILESTONE-8-IMPLEMENTATION.md`
- `docs/data-model/MILESTONE-8-SQLITE-SCHEMA.md`
- `src/Sasd.FinanceControl.App/Views/Reconciliation/BankTransactionSelectionDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Reconciliation/CostAllocationDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Reconciliation/CostCenterEditDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Reconciliation/ProjectEditDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Reconciliation/ReconciliationView.cs`
- `src/Sasd.FinanceControl.App/Views/Reconciliation/VoidReasonDialog.cs`
- `src/Sasd.FinanceControl.Application/Reconciliation/ICostCenterRepository.cs`
- `src/Sasd.FinanceControl.Application/Reconciliation/IProjectRepository.cs`
- `src/Sasd.FinanceControl.Application/Reconciliation/IReconciliationRepository.cs`
- `src/Sasd.FinanceControl.Application/Reconciliation/ReconciliationModels.cs`
- `src/Sasd.FinanceControl.Application/Reconciliation/ReconciliationService.cs`
- `src/Sasd.FinanceControl.Domain/Entities/ContractPaymentMatch.cs`
- `src/Sasd.FinanceControl.Domain/Entities/CostCenter.cs`
- `src/Sasd.FinanceControl.Domain/Entities/FinanceProject.cs`
- `src/Sasd.FinanceControl.Domain/Entities/InvoiceLineCostAllocation.cs`
- `src/Sasd.FinanceControl.Domain/Entities/InvoicePaymentAllocation.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteCostCenterRepository.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteProjectRepository.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteReconciliationRepository.cs`
- `tests/Sasd.FinanceControl.Application.Tests/ReconciliationServiceTests.cs`
- `tests/Sasd.FinanceControl.Domain.Tests/ReconciliationDomainTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/SqliteReconciliationPersistenceTests.cs`

### Geänderte Dateien

- `README.md`
- `docs/roadmap/060_Roadmap.md`
- `src/Sasd.FinanceControl.App/Forms/MainForm.cs`
- `src/Sasd.FinanceControl.App/Presentation/NavigationCatalog.cs`
- `src/Sasd.FinanceControl.App/Presentation/NavigationTarget.cs`
- `src/Sasd.FinanceControl.App/Program.cs`
- `src/Sasd.FinanceControl.App/Views/DashboardView.cs`
- `src/Sasd.FinanceControl.App/Views/Invoices/InvoiceManagementView.cs`
- `src/Sasd.FinanceControl.App/Views/PageViewFactory.cs`
- `src/Sasd.FinanceControl.Application/Banking/IBankingRepository.cs`
- `src/Sasd.FinanceControl.Domain/Entities/Invoice.cs`
- `src/Sasd.FinanceControl.Domain/Entities/InvoiceStatus.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Migrations/MigrationCatalog.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteBankingRepository.cs`
- `tests/Sasd.FinanceControl.App.Tests/NavigationCatalogTests.cs`
- `tests/Sasd.FinanceControl.Application.Tests/BankingServiceTests.cs`

### Gelöschte Dateien

- keine
