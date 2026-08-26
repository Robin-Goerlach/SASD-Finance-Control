# SASD Finance Control – Milestone 2 Manifest

## Ziel

Milestone 2 implementiert die Roadmap-Phase **Stammdaten** auf Basis des nachweislich erfolgreich gebauten und getesteten Milestone 1.

Enthalten sind Lieferanten, hierarchische Kategorien, Bankkonten-Stammdaten, SQLite-Persistenz, fortlaufende Schemamigrationen, Suche/Filter, Soft-Deactivation und die dazugehörigen Tests.

## Umfang gegenüber Milestone 1

- 40 neue Dateien inklusive Milestone-2-Dokumentation und Manifest
- 13 geänderte Dateien
- 53 Dateien im Overlay
- 69 C#-Dateien im zusammengeführten Milestone-2-Code-Stand
- 45 neue/geänderte C#-Dateien
- 11 Projekte in der Solution, einschließlich eines neuen Infrastructure-/Integrationstestprojekts

## Wesentliche neue Bereiche

### Domain

- `Supplier` als echtes Stammdaten-Aggregat
- `Category`
- `BankAccount`
- `IbanValidator`
- `BicValidator`

### Application

- Supplier Requests/DTOs/Service/Repository Contract
- Category Requests/DTOs/Service/Repository Contract
- BankAccount Requests/DTOs/Service/Repository Contract
- `IDatabaseInitializer`
- fachliche Exceptions für Dubletten und nicht mehr vorhandene Stammdaten

### Infrastructure

- `Microsoft.Data.Sqlite` 8.0.30
- `SqliteConnectionFactory`
- `SqliteDatabaseInitializer`
- versionierter `MigrationCatalog`
- `SqliteSupplierRepository`
- `SqliteCategoryRepository`
- `SqliteBankAccountRepository`

### WinForms

- `IPageViewFactory` / `PageViewFactory`
- Lieferantenverwaltung
- Kategorienverwaltung
- Bankkontenverwaltung
- aktualisiertes Dashboard und Navigation

### Tests

- zusätzliche Domain-Tests
- Application-Service-Tests mit In-Memory-Fakes
- neues `Sasd.FinanceControl.Infrastructure.Tests`
- SQLite-Migrations-, Roundtrip- und Constraint-Tests

## Geänderte Dateien

- `Directory.Packages.props`
- `Sasd.FinanceControl.sln`
- `src/Sasd.FinanceControl.App/Configuration/ApplicationPaths.cs`
- `src/Sasd.FinanceControl.App/Forms/MainForm.cs`
- `src/Sasd.FinanceControl.App/Presentation/NavigationCatalog.cs`
- `src/Sasd.FinanceControl.App/Presentation/NavigationTarget.cs`
- `src/Sasd.FinanceControl.App/Program.cs`
- `src/Sasd.FinanceControl.App/Views/DashboardView.cs`
- `src/Sasd.FinanceControl.App/Views/PlaceholderView.cs`
- `src/Sasd.FinanceControl.Domain/Entities/Supplier.cs`
- `src/Sasd.FinanceControl.Infrastructure/Sasd.FinanceControl.Infrastructure.csproj`
- `tests/Sasd.FinanceControl.App.Tests/NavigationCatalogTests.cs`
- `tests/Sasd.FinanceControl.Domain.Tests/SupplierTests.cs`

## Neue Dateien

- `APPLY-MILESTONE-2.md`
- `MILESTONE-2-MANIFEST.md`
- `docs/architecture/MILESTONE-2-IMPLEMENTATION.md`
- `docs/data-model/MILESTONE-2-SQLITE-SCHEMA.md`
- `src/Sasd.FinanceControl.App/Views/IPageViewFactory.cs`
- `src/Sasd.FinanceControl.App/Views/PageViewFactory.cs`
- `src/Sasd.FinanceControl.App/Views/MasterData/BankAccountMasterDataView.cs`
- `src/Sasd.FinanceControl.App/Views/MasterData/CategoryMasterDataView.cs`
- `src/Sasd.FinanceControl.App/Views/MasterData/SupplierMasterDataView.cs`
- `src/Sasd.FinanceControl.Application/BankAccounts/BankAccountModels.cs`
- `src/Sasd.FinanceControl.Application/BankAccounts/BankAccountService.cs`
- `src/Sasd.FinanceControl.Application/BankAccounts/IBankAccountRepository.cs`
- `src/Sasd.FinanceControl.Application/Categories/CategoryModels.cs`
- `src/Sasd.FinanceControl.Application/Categories/CategoryService.cs`
- `src/Sasd.FinanceControl.Application/Categories/ICategoryRepository.cs`
- `src/Sasd.FinanceControl.Application/Common/DuplicateMasterDataException.cs`
- `src/Sasd.FinanceControl.Application/Common/MasterDataNotFoundException.cs`
- `src/Sasd.FinanceControl.Application/Persistence/IDatabaseInitializer.cs`
- `src/Sasd.FinanceControl.Application/Suppliers/ISupplierRepository.cs`
- `src/Sasd.FinanceControl.Application/Suppliers/SupplierModels.cs`
- `src/Sasd.FinanceControl.Application/Suppliers/SupplierService.cs`
- `src/Sasd.FinanceControl.Domain/Entities/BankAccount.cs`
- `src/Sasd.FinanceControl.Domain/Entities/Category.cs`
- `src/Sasd.FinanceControl.Domain/Validation/BicValidator.cs`
- `src/Sasd.FinanceControl.Domain/Validation/IbanValidator.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Migrations/DatabaseMigration.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Migrations/MigrationCatalog.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteBankAccountRepository.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteCategoryRepository.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteSupplierRepository.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/SqliteConnectionFactory.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/SqliteDatabaseInitializer.cs`
- `tests/Sasd.FinanceControl.Application.Tests/BankAccountServiceTests.cs`
- `tests/Sasd.FinanceControl.Application.Tests/CategoryServiceTests.cs`
- `tests/Sasd.FinanceControl.Application.Tests/SupplierServiceTests.cs`
- `tests/Sasd.FinanceControl.Domain.Tests/BankAccountTests.cs`
- `tests/Sasd.FinanceControl.Domain.Tests/CategoryTests.cs`
- `tests/Sasd.FinanceControl.Domain.Tests/IbanValidatorTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/Sasd.FinanceControl.Infrastructure.Tests.csproj`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/SqliteMasterDataPersistenceTests.cs`

## Architekturentscheidungen

- technische IDs der neuen Stammdaten sind GUIDs
- Lieferanten erhalten zusätzlich eine sichtbare, automatisch reservierte Lieferantennummer
- SQLite wird ausschließlich aus Infrastructure angesprochen
- Application Services bleiben unabhängig von WinForms und SQLite
- Stammdaten werden deaktiviert statt physisch gelöscht
- das Datenbankschema wird ab Version 1 über unveränderliche, fortlaufende Migrationen versioniert
- Kategorien sind Klassifikationen und ausdrücklich keine Projekte oder Kostenstellen
- Rechnungspositions-Allokationen auf Projekte/Kostenstellen bleiben für einen späteren Rechnungs-/Controlling-Milestone vorgesehen
- Bankkonten enthalten keine Onlinebanking-Zugangsdaten
- Banktransaktionen werden in Milestone 2 noch nicht gespeichert

## Statische Prüfungen vor Paketierung

- alle XML-Projektdateien und Props erfolgreich geparst
- JSON-Konfiguration erfolgreich geparst
- alle Solution-Projektpfade existieren
- alle `ProjectReference`-Ziele existieren
- Projekt-Abhängigkeitsgraph ist zyklusfrei
- alle zentral verwalteten PackageReferences sind aufgelöst
- 69 C#-Dateien mit lexikalischem Delimiter-Check auf nicht geschlossene Strings, Kommentare und Klammern geprüft
- Migration-SQL gegen eine temporäre SQLite-Datenbank ausgeführt
- Supplier-Sequence mit `RETURNING` geprüft
- Root-/Sibling-Kategorie-Eindeutigkeit geprüft
- IBAN-Unique-Constraint geprüft
- ZIP nach Erstellung mit CRC-/Integritätstest geprüft

## Noch ausstehende verbindliche Prüfung

In der Erzeugungsumgebung steht kein .NET SDK zur Verfügung. Ein echter Microsoft-C#-Compilerlauf kann daher erst auf dem Entwicklungsrechner bzw. in GitHub Actions erfolgen.

Bitte nach dem Entpacken ausführen:

```powershell
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Das gewünschte Abnahmekriterium bleibt: **Build succeeded, 0 Warnings, 0 Errors und alle Tests grün.**
