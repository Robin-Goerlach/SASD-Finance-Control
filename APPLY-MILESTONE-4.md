# Apply Milestone 4

## Prerequisite

Apply this overlay to a repository that already contains the successfully built and tested Milestone 3 state.

Before applying the overlay, a clean Git working tree is strongly recommended:

```powershell
git status
```

Milestone 3 should already be committed/pushed before Milestone 4 is applied.

## Apply

Extract `SASD-Finance-Control-Milestone-4-Overlay.zip` directly over the repository root.

The overlay contains only Milestone 4 additions/changes; it is not a replacement for the entire repository.

## Build and test

From the repository root run:

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Please retain the complete output. Desired result:

- restore succeeds
- build succeeds
- 0 warnings
- 0 errors
- all tests pass

Milestone 4 adds a dedicated `Sasd.FinanceControl.Import.Tests` project, so the test output should now include that assembly as well.

## First application start

Run the app from Visual Studio or:

```powershell
dotnet run --project .\src\Sasd.FinanceControl.App\Sasd.FinanceControl.App.csproj -c Release
```

At startup, database migration `3` is applied automatically to an existing Milestone 3 database.

The existing local data root remains unchanged:

```text
%LOCALAPPDATA%\SASD\FinanceControl
```

Important paths:

```text
data\finance-control.db
documents\
logs\
backups\
```

## Recommended manual smoke test

Use disposable/sample banking data for this first test, not a real statement containing sensitive business information.

1. Open **Banking**.
2. Open the **Bankkonten** tab and make sure at least one test bank account exists.
3. Return to **Umsätze** and select exactly that bank account in the top combo box.
4. Click **CSV importieren …**.
5. Select a small CSV statement with columns such as `Buchungstag`, `Betrag`, `Waehrung` and `Verwendungszweck`.
6. Verify the preview before committing:
   - account
   - source filename
   - period
   - transaction count
   - Soll/Haben totals
   - detected encoding/delimiter
   - SHA-256
   - transaction rows
7. Click **Unveränderlich importieren**.
8. Confirm the transactions appear in **Umsätze**.
9. Open **Kontoauszüge** and confirm one statement row exists with the correct transaction count.
10. Open **Dokumente** and confirm the source CSV was archived as a bank-statement document.
11. Open the document details and verify a `BankStatement` link is present.
12. Close and restart the application; verify statement and transaction data persist.

## Duplicate test 1 – same source file

1. Import the exact same CSV again for the same bank account.
2. The preview must say that the source file is already imported.
3. No second statement or second bank transaction may be created.

## Duplicate test 2 – overlapping statements

If you have two disposable CSVs whose date ranges overlap and contain one identical transaction:

1. Import the first file.
2. Import the second file.
3. The second preview may mark the overlapping transaction as already known.
4. The second statement must still be stored as its own immutable source import.
5. The shared transaction must exist only once in `bank_transactions`, while both statements may reference it.

This is the purpose of the Milestone 4 many-to-many structure between statements and transactions.

## CSV formats intentionally handled

Milestone 4 uses a conservative format adapter and currently supports:

- semicolon, comma and tab separated files
- quoted CSV fields, including separators inside quoted text
- UTF-8, UTF-8 BOM, UTF-16 BOM and deterministic Latin-1 fallback
- common German and English banking header aliases
- metadata/preamble lines before the actual CSV header
- common German, ISO and slash date formats
- German (`1.234,56`) and international (`1,234.56`) decimal formatting
- signed amount columns
- separate Soll/Haben columns
- explicit Soll/Haben indicators combined with absolute amount columns; the normalized sign is shown as a preview warning
- optional value date
- optional counterparty/IBAN/SEPA references

If a bank export cannot be interpreted unambiguously, the importer is designed to fail instead of silently inventing data.

## Important Milestone 4 rules

- imported statement data is immutable
- imported transaction data is immutable
- SQLite triggers reject UPDATE/DELETE attempts on imported Banking statements, transactions and statement relations
- exact source bytes are archived through the Milestone 3 document archive
- amounts are persisted as invariant decimal strings, not floating-point values
- a transaction fingerprint includes the bank account and normalized source fields
- exact duplicate source files are detected per bank account
- overlapping statements may reuse an existing immutable transaction
- no PIN, TAN, bank login or banking API secret is stored

## What Milestone 4 intentionally does not do

- no supplier assignment to bank transactions yet
- no category assignment yet
- no invoice/contract/order payment matching yet
- no project or cost-center allocation yet
- no payment initiation or online banking
- no MT940/CAMT import yet
- no OCR/PDF statement parsing yet
- no editing/deleting imported bank source values

These boundaries keep Milestone 4 aligned with the roadmap. Milestone 5 can add payment assignments without mutating the banking source-of-truth layer.

## Suggested commit

After build, tests and smoke test are green:

```powershell
git add .
git commit -m "feat: implement milestone 4 banking"
git push
```

An optional milestone tag can then be added according to the repository's chosen versioning convention.
