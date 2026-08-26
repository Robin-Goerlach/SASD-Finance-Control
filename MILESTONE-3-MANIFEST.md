# SASD Finance Control – Milestone 3 Manifest

## Package type

Overlay for the successfully built/tested Milestone 2 repository state.

## Milestone goal

Phase 3 – Document archive:

- document import
- SHA-256 hashing
- document types
- document links
- revision-oriented / immutable storage foundation

## Main implementation files

### Domain

- `src/Sasd.FinanceControl.Domain/Entities/ArchivedDocument.cs`
- `src/Sasd.FinanceControl.Domain/Entities/DocumentLink.cs`
- `src/Sasd.FinanceControl.Domain/Entities/DocumentType.cs`
- `src/Sasd.FinanceControl.Domain/Entities/DocumentLinkTargetType.cs`

### Application

- `src/Sasd.FinanceControl.Application/Documents/DocumentArchiveService.cs`
- `src/Sasd.FinanceControl.Application/Documents/DocumentModels.cs`
- `src/Sasd.FinanceControl.Application/Documents/DocumentExceptions.cs`
- `src/Sasd.FinanceControl.Application/Documents/IDocumentRepository.cs`
- `src/Sasd.FinanceControl.Application/Documents/IDocumentStorage.cs`

### Infrastructure

- `src/Sasd.FinanceControl.Infrastructure/Documents/FileSystemDocumentStorage.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Repositories/SqliteDocumentRepository.cs`
- `src/Sasd.FinanceControl.Infrastructure/Persistence/Migrations/MigrationCatalog.cs`

### WinForms

- `src/Sasd.FinanceControl.App/Views/Documents/DocumentArchiveView.cs`
- `src/Sasd.FinanceControl.App/Views/Documents/DocumentImportDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Documents/DocumentMetadataDialog.cs`
- `src/Sasd.FinanceControl.App/Views/Documents/SupplierSelectionDialog.cs`
- composition/navigation/dashboard integration in existing app files

## Tests added/updated

- `tests/Sasd.FinanceControl.Domain.Tests/ArchivedDocumentTests.cs`
- `tests/Sasd.FinanceControl.Domain.Tests/DocumentLinkTests.cs`
- `tests/Sasd.FinanceControl.Application.Tests/DocumentArchiveServiceTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/FileSystemDocumentStorageTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/SqliteDocumentPersistenceTests.cs`
- `tests/Sasd.FinanceControl.Infrastructure.Tests/DocumentArchiveEndToEndTests.cs`
- `tests/Sasd.FinanceControl.App.Tests/NavigationCatalogTests.cs`

## Documentation

- `APPLY-MILESTONE-3.md`
- `docs/architecture/MILESTONE-3-IMPLEMENTATION.md`
- `docs/data-model/MILESTONE-3-SQLITE-SCHEMA.md`
- `MILESTONE-3-MANIFEST.md`

## Database change

Migration `2` adds:

- `documents`
- `document_links`
- supporting indexes
- unique SHA-256 content constraint
- unique document/target link constraint
- immutable flag constraint

Migration `1` from Milestone 2 is unchanged.

## Static verification performed before packaging

The generation environment does not contain a .NET SDK, therefore the final Microsoft compiler/test-run remains intentionally delegated to the user's Windows development machine.

Before packaging, the following checks were performed:

- all 11 `.csproj` project references resolve to existing files
- project-reference graph is acyclic
- all 11 solution projects resolve
- all project/build XML parses successfully
- 90 C# files in the reconstructed Milestone 3 working tree pass structural delimiter/string/comment scanning
- Migration 1 + Migration 2 SQL was executed against a temporary SQLite database using Python's SQLite runtime
- duplicate SHA-256 constraint was exercised successfully
- duplicate document-link constraint was exercised successfully
- ZIP CRC/integrity test is performed after package creation

The source tree contains 41 `[Fact]` declarations and 6 `[Theory]` declarations across all test projects after Milestone 3. These are declarations only; actual xUnit execution must be confirmed with `dotnet test`.

## Required acceptance commands

```powershell
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Target acceptance state:

```text
Build succeeded.
0 Warning(s)
0 Error(s)
All tests passed.
```
