# SASD Finance Control – Milestone 4 Manifest

## Milestone

**Milestone 4 – Banking foundation**

This overlay is based on the successfully built/tested Milestone 3 repository state and implements the Roadmap Phase 4 Banking scope without pulling Milestone 5 payment assignment into the source-of-truth layer.

## Functional scope

Milestone 4 adds:

- immutable bank-statement imports
- immutable normalized bank transactions
- CSV preview and confirmation flow
- SHA-256 source-file and transaction fingerprints
- duplicate statement detection per local bank account
- transaction reuse across overlapping statement exports
- many-to-many `BankStatement` ↔ `BankTransaction` source relationships
- exact `decimal` persistence as invariant strings
- source CSV archival via the Milestone 3 document archive
- semantic document-to-bank-statement links
- transaction and statement search/read models
- WinForms Banking workspace with transactions, statements and bank-account master data
- SQLite migration 3
- database triggers that reject UPDATE/DELETE of imported Banking source data
- a dedicated Import test project

## CSV adapter scope

The conservative CSV adapter currently handles:

- semicolon, comma and tab delimiters
- quoted fields
- metadata/preamble records before the CSV header
- UTF-8, UTF-8 BOM, UTF-16 BOM and deterministic Latin-1 fallback
- common German and English banking headers
- common German/ISO/slash dates
- German and international amount notation
- signed amount columns
- separate debit/credit amount columns
- absolute amount plus explicit Soll/Haben indicator with sign normalization warning
- optional value date, counterparty, IBAN and SEPA/bank references
- reversal/storno markers

Mandatory financial fields are intentionally parsed strictly. Ambiguous source rows fail instead of being silently invented or corrected.

## Database migration 3

New tables:

- `bank_statements`
- `bank_transactions`
- `bank_statement_transactions`

New source-data immutability triggers:

- `trg_bank_statements_no_update`
- `trg_bank_statements_no_delete`
- `trg_bank_transactions_no_update`
- `trg_bank_transactions_no_delete`
- `trg_bank_statement_transactions_no_update`
- `trg_bank_statement_transactions_no_delete`

## Architecture boundary

Milestone 4 intentionally does **not** add supplier/category/invoice/contract/project/cost-center columns to imported bank transactions. Those are later auditable enrichments and belong to Milestone 5 or later relation tables.

No PIN, TAN, online-banking login or API banking secret is stored.

## Solution state

- Projects in solution: **12**
- C# source/test files in reconstructed repository state: **104**
- xUnit declarations found statically: **52 `[Fact]` + 6 `[Theory]`**
- New project: `tests/Sasd.FinanceControl.Import.Tests`

## Verification performed before packaging

The assistant environment does not contain a .NET SDK, therefore the final Microsoft compiler/test run must be performed on the user's Windows development machine.

Before packaging, the generated state was checked for:

- parseable `.csproj`, `.props`, `.targets` XML
- parseable JSON files
- all project references resolve
- all 12 solution project paths resolve
- project dependency graph is acyclic
- structural C# delimiter/string/comment balance across all 104 `.cs` files
- migration order 1 → 2 → 3
- execution of all migration SQL against a fresh temporary SQLite database
- foreign-key compatible seed inserts for account/document/statement/transaction/link rows
- duplicate statement unique constraint
- all six Banking immutability triggers rejecting direct UPDATE/DELETE attempts
- `PRAGMA integrity_check = ok`

The final ZIP is additionally checked after creation for archive CRC integrity and byte-for-byte equality against the selected overlay files.

## Changed/new files relative to Milestone 3

- **Added:** `APPLY-MILESTONE-4.md`
- **Modified:** `Sasd.FinanceControl.sln`
- **Added:** `docs/architecture/MILESTONE-4-IMPLEMENTATION.md`
- **Added:** `docs/data-model/MILESTONE-4-SQLITE-SCHEMA.md`
- **Modified:** `src/Sasd.FinanceControl.App/Configuration/ApplicationPaths.cs`
- **Modified:** `src/Sasd.FinanceControl.App/Forms/MainForm.cs`
- **Modified:** `src/Sasd.FinanceControl.App/Presentation/NavigationCatalog.cs`
- **Modified:** `src/Sasd.FinanceControl.App/Program.cs`
- **Modified:** `src/Sasd.FinanceControl.App/Sasd.FinanceControl.App.csproj`
- **Added:** `src/Sasd.FinanceControl.App/Views/Banking/BankStatementImportPreviewDialog.cs`
- **Added:** `src/Sasd.FinanceControl.App/Views/Banking/BankingView.cs`
- **Modified:** `src/Sasd.FinanceControl.App/Views/DashboardView.cs`
- **Modified:** `src/Sasd.FinanceControl.App/Views/MasterData/BankAccountMasterDataView.cs`
- **Modified:** `src/Sasd.FinanceControl.App/Views/PageViewFactory.cs`
- **Added:** `src/Sasd.FinanceControl.Application/Banking/BankingFingerprint.cs`
- **Added:** `src/Sasd.FinanceControl.Application/Banking/BankingModels.cs`
- **Added:** `src/Sasd.FinanceControl.Application/Banking/BankingService.cs`
- **Added:** `src/Sasd.FinanceControl.Application/Banking/IBankStatementFileImporter.cs`
- **Added:** `src/Sasd.FinanceControl.Application/Banking/IBankingRepository.cs`
- **Added:** `src/Sasd.FinanceControl.Domain/Entities/BankStatement.cs`
- **Modified:** `src/Sasd.FinanceControl.Domain/Entities/BankTransaction.cs`
- **Added:** `src/Sasd.FinanceControl.Import/Banking/CsvBankStatementFileImporter.cs`
- **Modified:** `src/Sasd.FinanceControl.Import/Sasd.FinanceControl.Import.csproj`
- **Modified:** `src/Sasd.FinanceControl.Infrastructure/Persistence/Migrations/MigrationCatalog.cs`
- **Added:** `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteBankingRepository.cs`
- **Modified:** `tests/Sasd.FinanceControl.App.Tests/NavigationCatalogTests.cs`
- **Added:** `tests/Sasd.FinanceControl.Application.Tests/BankingServiceTests.cs`
- **Modified:** `tests/Sasd.FinanceControl.Architecture.Tests/LayerDependencyTests.cs`
- **Added:** `tests/Sasd.FinanceControl.Domain.Tests/BankStatementTests.cs`
- **Added:** `tests/Sasd.FinanceControl.Import.Tests/CsvBankStatementFileImporterTests.cs`
- **Added:** `tests/Sasd.FinanceControl.Import.Tests/Sasd.FinanceControl.Import.Tests.csproj`
- **Added:** `tests/Sasd.FinanceControl.Infrastructure.Tests/SqliteBankingPersistenceTests.cs`

- **Added:** `MILESTONE-4-MANIFEST.md` (this file)

## Required user-side verification

From the repository root after applying the overlay:

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Target: **0 warnings, 0 errors, all tests green.**
