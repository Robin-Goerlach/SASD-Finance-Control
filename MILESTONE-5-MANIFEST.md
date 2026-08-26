# SASD Finance Control – Milestone 5 Manifest

## Basis

Milestone 5 baut auf dem vom Anwender erfolgreich geprüften Milestone-4-Stand auf:

- `dotnet clean`: erfolgreich
- `dotnet restore`: erfolgreich
- Release-Build: 0 Warnungen / 0 Fehler
- alle Milestone-4-Tests: grün
- anschließend auf `main` gepusht

## Fachlicher Umfang

Milestone 5 implementiert **Zahlungszuordnung / Zahlungsklärung**:

- Lieferant ↔ Banktransaktion
- Finanzkategorie ↔ Banktransaktion
- Status `Unresolved`, `Resolved`, `Ignored`
- interne Klärungsnotiz
- ungeklärte Zahlungen als Arbeitsliste
- Suche und Filter
- historische Zuordnungen auf deaktivierte Stammdaten bleiben lesbar
- keine neuen Zuordnungen auf deaktivierte Stammdaten
- unveränderliche Bankquelle bleibt unangetastet

## Bewusste Abgrenzung

Rechnungen, Verträge und Bestellungen existieren noch nicht als Fachaggregate. Milestone 5 erzeugt deshalb keine generischen Platzhalter-IDs. Die konkreten Zahlungsbeziehungen werden mit typisierten Foreign Keys ergänzt, sobald diese Module implementiert sind.

Projekte/Kostenstellen bleiben ebenfalls eigenständige spätere Allokationsdimensionen und werden nicht mit Finanzkategorien vermischt.

## Datenbank

Neue Migration:

- Version 4 – `Milestone 5 payment assignment`

Neue Tabelle:

- `bank_transaction_assignments`

Neue Indizes:

- `ix_bank_transaction_assignments_supplier`
- `ix_bank_transaction_assignments_category`
- `ix_bank_transaction_assignments_status`

Neue Trigger:

- `trg_bank_transaction_assignments_no_delete`
- `trg_bank_transaction_assignments_identity`

## Neue Domain-/Application-Komponenten

- `PaymentResolutionStatus`
- `PaymentAssignment`
- `PaymentAssignmentSearchCriteria`
- `SavePaymentAssignmentRequest`
- `PaymentAssignmentListItem`
- `PaymentAssignmentDetails`
- `PaymentAssignmentStatistics`
- `IPaymentAssignmentRepository`
- `PaymentAssignmentService`

## Neue Infrastructure-Komponente

- `SqlitePaymentAssignmentRepository`

## Neue UI-Komponenten

- Navigationsziel `Payments`
- `PaymentAssignmentView`
- `PaymentAssignmentDialog`

## Neue Tests

- `PaymentAssignmentTests`
- `PaymentAssignmentServiceTests`
- `SqlitePaymentAssignmentPersistenceTests`
- zusätzliche Navigationstests für Phase 5

## Vor Auslieferung durchgeführte statische Prüfungen

In der Erzeugungsumgebung steht kein .NET SDK zur Verfügung. Daher wird kein nicht ausgeführter Compilerlauf behauptet.

Tatsächlich durchgeführt wurden:

- alle `.csproj` / `.props` / `.targets` XML-Dateien geparst
- alle ProjectReferences auf existierende Ziele geprüft
- alle 12 Solution-Projekte auf existierende Projektdateien geprüft
- alle C#-Dateien strukturell auf ausgeglichene Klammern, Strings und Kommentare geprüft
- Migrationen 1–4 aus `MigrationCatalog` extrahiert und in einer echten temporären SQLite-Datenbank ausgeführt
- `PRAGMA integrity_check` => `ok`
- Milestone-5-CHECK-Constraints praktisch geprüft
- Aktualisierung einer Zahlungszuordnung praktisch geprüft
- DELETE-Trigger praktisch geprüft

Der maßgebliche Compiler-/Testlauf erfolgt anschließend auf der Anwender-Maschine mit dem Microsoft .NET 8 SDK.

## Overlay-Dateien

Das Milestone-5-Overlay enthält **25** neue oder geänderte Dateien:

- `APPLY-MILESTONE-5.md`
- `MILESTONE-5-MANIFEST.md`
- `docs/architecture/MILESTONE-5-IMPLEMENTATION.md`
- `docs/data-model/MILESTONE-5-SQLITE-SCHEMA.md`
- `docs/roadmap/060_Roadmap.md`
- `src/Sasd.FinanceControl.App/Forms/MainForm.cs`
- `src/Sasd.FinanceControl.App/Presentation/NavigationCatalog.cs`
- `src/Sasd.FinanceControl.App/Presentation/NavigationTarget.cs`
- `src/Sasd.FinanceControl.App/Program.cs`
- `src/Sasd.FinanceControl.App/Views/Banking/BankingView.cs`
- `src/Sasd.FinanceControl.App/Views/DashboardView.cs`
- `src/Sasd.FinanceControl.App/Views/PageViewFactory.cs`
- `src/Sasd.FinanceControl.App/Views/Payments/PaymentAssignmentDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Payments/PaymentAssignmentView.cs`
- `src/Sasd.FinanceControl.Application/Payments/IPaymentAssignmentRepository.cs`
- `src/Sasd.FinanceControl.Application/Payments/PaymentAssignmentModels.cs`
- `src/Sasd.FinanceControl.Application/Payments/PaymentAssignmentService.cs`
- `src/Sasd.FinanceControl.Domain/Entities/PaymentAssignment.cs`
- `src/Sasd.FinanceControl.Domain/Entities/PaymentResolutionStatus.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Migrations/MigrationCatalog.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqlitePaymentAssignmentRepository.cs`
- `tests/Sasd.FinanceControl.App.Tests/NavigationCatalogTests.cs`
- `tests/Sasd.FinanceControl.Application.Tests/PaymentAssignmentServiceTests.cs`
- `tests/Sasd.FinanceControl.Domain.Tests/PaymentAssignmentTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/SqlitePaymentAssignmentPersistenceTests.cs`
