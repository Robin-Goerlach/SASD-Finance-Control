# Apply Milestone 3

## Prerequisite

Apply this overlay to a repository that already contains the successfully built and tested Milestone 2 state.

Before applying the overlay, a clean Git working tree is strongly recommended:

```powershell
git status
```

If Milestone 2 has not yet been committed, create a checkpoint first.

## Apply

Extract `SASD-Finance-Control-Milestone-3-Overlay.zip` directly over the repository root.

The overlay contains only Milestone 3 additions/changes; it is not a replacement for the whole repository.

## Build and test

From the repository root run:

```powershell
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore
dotnet test Sasd.FinanceControl.sln -c Release --no-build
```

Please retain the complete output. The desired result is:

- restore succeeds
- build succeeds
- 0 warnings
- 0 errors
- all tests pass

## First application start

Run the app from Visual Studio or:

```powershell
dotnet run --project .\src\Sasd.FinanceControl.App\Sasd.FinanceControl.App.csproj -c Release
```

At startup, database migration `2` is applied automatically to an existing Milestone 2 database.

Default local data location remains below:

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

## Manual smoke test

1. Open **Dokumente**.
2. Import a small PDF or text file.
3. Choose a document type and optionally a supplier.
4. Confirm that the new row appears.
5. Select the document and run **Integrität prüfen**.
6. Confirm the result reports an intact file.
7. Open **Details / Metadaten**, change only source/notes/type/date and save.
8. Confirm the SHA-256 and archive path remain unchanged.
9. Use **Öffnen** and verify the normal Windows application opens the archived file.
10. Import the exact same source file again.
11. Confirm Finance Control reports that identical content already exists instead of creating a duplicate.
12. Link another supplier if available and inspect **Details / Metadaten** again.
13. Close and restart Finance Control; confirm the archive metadata remains available.

## Optional integrity-failure smoke test

This deliberately simulates external tampering. Only do it with a disposable test document.

1. Use the details dialog to note the relative archive path.
2. Close Finance Control.
3. Locate the corresponding file under `%LOCALAPPDATA%\SASD\FinanceControl\documents`.
4. Remove its read-only attribute manually and alter the file.
5. Restart Finance Control.
6. Run **Integrität prüfen**.
7. The document must be reported as modified/damaged.
8. **Öffnen** must refuse to open the altered archive content through Finance Control.

Do not perform this test with a real business document.

## What Milestone 3 intentionally does not do

- no OCR
- no PDF text indexing
- no document deletion
- no bank statement import yet
- no invoices/contracts/orders yet
- no backup implementation yet
- no audit log yet

## Suggested commit

After build, tests and smoke test are green:

```powershell
git add .
git commit -m "feat: implement milestone 3 document archive"
git push
```

An optional milestone tag can then be added according to the repository's chosen versioning convention.
