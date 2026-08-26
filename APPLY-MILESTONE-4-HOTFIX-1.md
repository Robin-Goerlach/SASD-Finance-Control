# SASD Finance Control – Milestone 4 Hotfix 1

This hotfix corrects the two compile-time defects reported by the first real .NET build of Milestone 4.

## Fixed defects

1. `CsvBankStatementFileImporter.cs`
   - Parenthesizes the C# switch expression before calling `.Trim()`.
   - Fixes compiler errors `CS1003` around line 226.

2. `SqliteBankingPersistenceTests.cs`
   - Passes the existing `_clock` test dependency to `SqliteDocumentRepository`.
   - Fixes compiler error `CS7036` around line 149.

## Apply

Extract this ZIP directly over the repository root after the original Milestone 4 overlay.

Then run:

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Please retain the full build/test output. Additional errors, if any, can only become visible after these first compiler blockers are removed.
