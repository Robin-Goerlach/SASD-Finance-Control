# AGENTS.md

Repository-wide instructions for coding agents working on **SASD Finance Control**.

This file is intentionally more detailed than a normal contributor note. Finance Control stores financial evidence and contains several invariants that can be broken by apparently harmless UI, persistence, or migration changes. Read this file before changing code.

## 1. Purpose and product boundary

SASD Finance Control is a local-first Windows desktop application for internal financial control and traceability. It connects bank statements and bank transactions with suppliers, contracts, subscriptions, orders, invoices, documents, payments, projects, cost centers, reports, backups, and operational assets.

The central business invariant is:

> **The bank statement is the Single Point of Truth for money that actually moved.**

Consequences:

- A contract describes an obligation or expected payment; it does not prove payment.
- An invoice describes a claim; it does not prove payment.
- A purchase order describes procurement; it does not prove payment.
- A payment status must be derived from links to real bank transactions, not from an arbitrary UI checkbox.
- Imported/finalized banking source data is evidence and must not be silently rewritten later.

Finance Control is currently **not** intended to become a complete bookkeeping/accounting system, ERP, CRM, tax engine, online-banking client, or warehouse system. Do not expand those boundaries without an explicit strategy decision.

## 2. Source of truth before every task

The checked-out repository is authoritative. Do not rely on an old chat summary, milestone number, generated ZIP name, or this file for facts that can be verified from the current tree.

Before coding, inspect at least:

```powershell
git status --short
git log --oneline -10
dotnet --info
```

Then read the files relevant to the task, especially:

- `README.md`
- `docs/roadmap/060_Roadmap.md`
- the newest applicable `MILESTONE-*-MANIFEST.md`
- the newest applicable file under `docs/architecture/`
- the newest applicable file under `docs/data-model/`
- `Directory.Build.props`
- `Directory.Packages.props`
- `global.json`
- `.github/workflows/dotnet.yml`

For a bug, inspect the complete call chain and existing tests before editing. Prefer extending an existing feature over creating a parallel implementation.

## 3. Repository architecture

The solution is `Sasd.FinanceControl.sln` and follows a layered architecture.

### `Sasd.FinanceControl.Domain`

Contains business entities, value semantics, invariants, deterministic calculations, and domain behavior.

Rules:

- Must not reference WinForms.
- Must not reference SQLite, file-system adapters, logging providers, or application configuration.
- Must not perform UI validation or show messages.
- Keep money calculations deterministic and use `decimal`, never `double` or `float` for monetary values.
- Domain invariants belong here when they are independent of persistence and UI.

### `Sasd.FinanceControl.Application`

Contains use cases, orchestration, validation at application boundaries, query/request/response models, and ports/interfaces.

Rules:

- May depend on Domain.
- Must not know WinForms controls.
- Must not embed SQL.
- Define infrastructure-facing ports here when the use case needs persistence, files, clocks, imports, or exports.
- Keep application services explicit and understandable; do not introduce a framework merely to reduce a few lines of code.

### `Sasd.FinanceControl.Infrastructure`

Implements SQLite persistence, repositories, migrations, document/file storage, backup operations, and other technical adapters.

Rules:

- Preserve SQLite foreign keys, indexes, uniqueness rules, checks, and protection triggers.
- Do not bypass repository/application invariants with ad-hoc SQL in the UI.
- File-system operations involving evidence must be crash-aware and integrity-checked where practical.
- Keep connections short-lived and explicitly disposed.

### `Sasd.FinanceControl.Import`

Contains parsing/import adapters and format-specific interpretation.

Rules:

- Parsing must be deterministic.
- Invalid or ambiguous source data must be reported, not guessed silently.
- Preview/dry-run behavior must not mutate persistent state.
- Preserve provenance of imported data.

### `Sasd.FinanceControl.Export`

Contains export-oriented functionality. Keep exported calculations consistent with the Application/Domain model; do not reimplement financial rules differently here.

### `Sasd.FinanceControl.App`

WinForms presentation and composition root.

Rules:

- Forms/UserControls are presentation only.
- Do not move business rules into event handlers.
- User-facing labels and error messages should remain German unless an existing screen deliberately uses another language.
- Keep DPI scaling and keyboard accessibility in mind.
- Long-running I/O must be asynchronous and cancellation-aware.

### Tests

The solution contains Domain, Application, Infrastructure, Import, App, and Architecture test projects. Add tests at the layer where the behavior lives, plus a regression test when fixing a real bug.

## 4. Architecture changes that require an explicit decision

Do **not** introduce the following on your own merely because they are familiar or fashionable:

- EF Core replacing the existing SQLite approach
- MediatR
- event sourcing
- CQRS infrastructure beyond simple task-specific read/write models
- message buses
- microservices
- generic repository frameworks
- AutoMapper-style global mapping layers
- a DI container other than the one already used
- cloud storage
- direct bank APIs / online banking credentials
- a direct AI-provider API
- background synchronization services
- a second UI framework

If a task truly needs one of these, document the need and trade-offs first instead of silently changing the architecture.

## 5. Financial and persistence invariants

### 5.1 Banking evidence is immutable after finalization

Imported and manually finalized bank statements/transactions are source evidence. Existing SQLite protection rules must continue to prevent inappropriate physical deletion or rewriting of their identity/source content.

Do not add an ordinary Edit/Delete button for finalized bank transactions or statements.

Corrections should be modeled explicitly (for example reversal/correction workflows) rather than altering historical truth.

### 5.2 Manual statements are not original bank exports

A manually entered statement may be finalized into Banking truth only through the established application path. The generated CSV evidence is a **generated manual evidence snapshot**, not an original bank file. Preserve that distinction in metadata, labels, logs, and documentation.

### 5.3 Duplicate detection must remain deterministic

The Banking subsystem uses stable fingerprints/hashes so overlapping imports or identical source data do not silently create duplicate bank transactions. Do not weaken duplicate detection to make a new importer easier to implement.

When changing fingerprint inputs, treat compatibility as a migration/architecture concern and add regression coverage.

### 5.4 Payment state is derived

Do not add a free-standing `Paid = true` style switch for invoices. Invoice payment state is derived from payment allocations linked to bank transactions.

### 5.5 Currency dimensions must not be mixed silently

Do not add amounts in different currencies unless an explicit, traceable exchange-rate model exists. Reports should keep currencies separated when no reliable conversion basis exists.

### 5.6 Project and cost-center dimensions are parallel

Project allocation and cost-center allocation are different reporting dimensions. Do not add both dimensions together as if they were independent expenses.

### 5.7 Stable business numbers

Stable numbers such as `SUP-...`, `INV-...`, `PO-...`, `CON-...`, and `AST-...` are business identifiers. Preserve uniqueness and existing generation semantics. Do not renumber existing records.

Number gaps after a failed reservation are preferable to reusing a number unless the project explicitly changes that rule.

## 6. SQLite migration rules

- Treat already released/applied migrations as immutable history.
- Add a new migration for schema changes; do not rewrite an old migration merely to make a fresh database look nicer.
- Register every migration in the existing migration catalog.
- Migrations must be deterministic and transactional where SQLite permits it.
- Preserve `PRAGMA foreign_keys = ON` behavior.
- Add indexes for new foreign keys or search paths when justified by actual access patterns.
- Use database constraints/triggers for invariants that must survive application bugs.
- Never drop protection triggers merely to make an update test pass.
- Add Infrastructure tests that create a fresh database and execute all migrations sequentially.
- After schema work, verify `PRAGMA integrity_check` in the appropriate test/helper path.

Planned hardening may add migration checksums. Until that exists, be especially strict about never editing published migration SQL.

## 7. Document archive rules

The document archive is local and content-addressed. Preserve these properties:

- SHA-256 identifies content.
- Original evidence bytes must not be silently changed after archival.
- Avoid duplicate physical storage for identical content when the existing archive semantics already deduplicate it.
- Domain links to documents are metadata relationships; do not copy the same evidence file into multiple arbitrary folders just because it is linked to multiple entities.
- Verify content before final publication/move when using staging files.
- Never treat a generated derivative as the original source without explicit provenance metadata.

A future hardening task is recovery/reconciliation when the file write succeeds but the database write fails. If implementing that, prefer an explicit pending/completed or reconciliation design over deleting files blindly.

## 8. WinForms state and asynchronous UI rules

Finance Control has already experienced a real race condition where an old `DataGridView.SelectionChanged` load could restore Edit mode after the user clicked **Neu**, causing the next save to update the old entity instead of inserting a new one.

This class of bug must not return.

### 8.1 Create/Edit state is explicit

Use the existing `EditorSession` pattern where applicable.

The editor mode must be explicit:

- `None`
- `Create`
- `Edit`

Never decide Insert versus Update solely from:

- `DataGridView.CurrentRow`
- `SelectedRows`
- `SelectedItem`
- `SelectedIndex`
- whether an ID textbox happens to contain text

The grid decides what the user wants to view. The editor session decides whether Save means Create or Update.

### 8.2 Latest asynchronous request wins

Use the existing `AsyncRequestGate`/generation/cancellation approach for overlapping list/detail loads.

An old slow request must never overwrite UI state belonging to a newer request.

On `Neu`, cancel/invalidate obsolete selection/detail loads before starting Create mode.

On dispose, cancel lifetime tokens and do not update disposed controls.

### 8.3 Do not use `async void` except event handlers

Event handlers may be `async`; reusable logic should return `Task` and accept `CancellationToken` when it performs I/O.

### 8.4 Keep busy state exception-safe

If UI is disabled or `UseWaitCursor` is enabled, restore state in `finally` blocks.

## 9. Coding style and documentation

The maintainer values readable, teachable code over premature micro-optimization.

- Keep nullable analysis clean.
- CI treats compiler warnings as errors; new code must build with zero warnings.
- Prefer ordinary readable C# over clever compressed one-liners.
- Use C# 12/.NET 8 features when they improve clarity, not just novelty.
- Public production types and members should have meaningful XML documentation where intent is not obvious.
- Add inline comments for **why**, invariants, race-condition defenses, transaction boundaries, and non-obvious finance rules.
- Do not add comments that merely translate the next line of code into English/German.
- Keep methods cohesive; extract parsing/validation/layout helpers when a Form or service becomes difficult to review.
- Do not reformat unrelated files in a feature change.
- Preserve existing naming conventions and namespaces.
- Use `DateOnly` for business dates when time-of-day has no meaning; use `DateTimeOffset` for audit/import timestamps.
- Use culture-aware parsing only at input boundaries; store normalized values internally.

## 10. Error handling and diagnostics

- Do not swallow exceptions silently.
- User messages should be understandable and should not expose secrets or stack traces.
- Log technical context through the existing logging abstractions.
- Map SQLite constraint failures as specifically as practical; do not describe every `SQLITE_CONSTRAINT` as the same uniqueness error.
- Cancellation is not an error; handle expected `OperationCanceledException` without alarming the user.
- Preserve the original exception as an inner/logged exception when translating to a user/domain error.

## 11. Test rules

Use xUnit and the existing test style.

### Required coverage for new behavior

Add the smallest useful combination of:

- Domain unit tests for business invariants/calculations.
- Application tests for use-case orchestration and validation.
- Infrastructure tests against real temporary SQLite databases for SQL, migrations, constraints, triggers, and repositories.
- Import tests for parser variants, invalid input, locale/encoding/delimiter behavior, and duplicate behavior.
- App tests for reusable UI state coordinators such as `EditorSession` and `AsyncRequestGate`.
- Architecture tests when changing project references or layer boundaries.

Every bug fix should include a regression test that fails for the original bug when feasible.

Use only synthetic data in tests:

- fictional suppliers and people
- documentation ranges such as `DE00...` only when clearly invalid/synthetic, or generated valid test IBANs that cannot be mistaken for user data
- synthetic invoice numbers, references, descriptions, amounts, and files

Never copy real bank statements, real counterparties, real account identifiers, real invoices, personal documents, backups, logs, or production databases into tests or commits.

## 12. Required verification before declaring a task complete

From the repository root run:

```powershell
dotnet clean Sasd.FinanceControl.sln
dotnet restore Sasd.FinanceControl.sln
dotnet build Sasd.FinanceControl.sln -c Release --no-restore -warnaserror
dotnet test Sasd.FinanceControl.sln -c Release --no-build
git diff --check
```

For manual UI verification:

```powershell
dotnet run --project src\Sasd.FinanceControl.App\Sasd.FinanceControl.App.csproj -c Release
```

Completion target:

- **0 warnings**
- **0 errors**
- **all tests green**
- no unintended generated files
- no real user/financial data in the diff

If the environment cannot run a command, say so explicitly. Never claim a successful build/test that was not actually executed.

## 13. Git and data hygiene

Before and after changes inspect:

```powershell
git status --short
git diff --stat
git diff --check
```

Never commit:

- `bin/`, `obj/`, `.vs/`, `TestResults/`
- SQLite databases or WAL/SHM files
- backups
- logs containing real data
- imported bank statements
- real invoices/contracts
- document-archive payloads
- credentials, API keys, passwords, PINs, TANs, tokens, certificates/private keys
- local user configuration containing sensitive paths or values

Do not run destructive Git commands (`reset --hard`, `clean -fd`, broad checkout/restore) unless the user explicitly asks and the consequences are clear.

Do not overwrite unrelated uncommitted user changes.

## 14. Change scope and agent autonomy

For an assigned task:

1. Inspect the current implementation and tests.
2. State the implementation plan briefly in the work log/output.
3. Make the smallest coherent change that fully solves the task.
4. Add/update tests.
5. Update documentation when behavior, schema, or operating procedure changes.
6. Run the full required verification.
7. Report changed files, migrations, test results, manual smoke-test steps, and any remaining risk.

Do not stop after producing a code sketch if the repository and tools allow a complete implementation.

At the same time, do not invent large product requirements. If a task requires a material strategy/product decision, document the options and pause at that boundary instead of silently choosing a new architecture.

## 15. Immediate requested task: manual bank-statement capture UI

The maintainer explicitly wants a form with which **Kontoauszüge can be entered manually**.

### Important: inspect before implementing

Current/newer repository states may already contain:

- `src/Sasd.FinanceControl.App/Views/Banking/ManualBankStatementDialog.cs`
- `BankingView.CaptureManualStatementAsync()`
- `BankingService.CreateManualStatementAsync(...)`
- `IManualBankStatementSourceWriter`

If these exist, **do not create a duplicate second manual-statement subsystem**. Audit the existing implementation, preserve its established persistence path, and improve/complete the user experience and tests.

If the current checkout does not contain them, implement equivalent behavior using the existing Banking architecture rather than bypassing it.

### 15.1 Functional goal

From the Banking workspace, after selecting exactly one bank account, the user must be able to open **“Manuell erfassen …”** and enter one complete statement.

Header fields:

- selected bank account (read-only display)
- account currency (read-only display)
- statement number (optional)
- period from
- period to
- opening balance (optional)
- closing balance (optional)

Transaction grid, one row per booking:

- booking date (required)
- value date (optional)
- amount (required, non-zero)
- direction: `Soll` / `Haben` (required)
- counterparty name (optional)
- raw/original description / purpose text (required)
- counterparty IBAN (optional)
- mandate reference (optional)
- End-to-End ID (optional)
- bank reference (optional)
- reversal/storno flag

Useful UI actions:

- add booking row
- remove selected booking row
- keyboard-friendly navigation/editing
- Cancel
- Finalize/`Abschließen`

Prefer clear validation feedback that includes the affected row number.

### 15.2 Persistence semantics

Until the user clicks **Abschließen**, manual entries are transient UI state. Do not persist half-entered bank truth automatically unless a separate draft concept is explicitly approved.

On finalization:

1. Validate the statement header and every transaction.
2. Ensure `periodFrom <= periodTo`.
3. Require at least one transaction.
4. Require every booking date to be inside the statement period.
5. Require non-zero amounts and a raw/original description.
6. Normalize `Soll` to debit/negative and `Haben` to credit/positive exactly once at the application boundary.
7. If both opening and closing balances are supplied, require:

   `opening balance + signed transactions = closing balance`

   using the project's existing decimal rounding convention.
8. Produce deterministic CSV evidence through the existing `IManualBankStatementSourceWriter` (or equivalent existing port).
9. Parse that generated file through the regular bank-statement importer as an additional validation boundary.
10. Archive the generated evidence with explicit provenance that it is manual/generated, not an original bank export.
11. Persist through the same immutable Banking repository path and duplicate/fingerprint logic as other bank statements.
12. Delete staging/temp files in a `finally` path, including after cancellation/failure where safe.
13. Refresh statement and transaction lists only after successful completion.

Do not add direct SQL from the Form.

### 15.3 UX improvements to prefer when the existing form already works

Without changing the financial model unnecessarily, improve the existing form where useful:

- visible running totals for Soll, Haben, and net movement
- visible calculated expected closing balance when opening balance is known
- clear mismatch indicator when closing balance is entered and does not reconcile
- sensible default booking date within the selected period
- validation/error focus on the offending cell/row
- prevent accidental finalization while a grid cell is still in invalid edit state
- make column widths usable at normal and high-DPI settings
- preserve Tab/Shift+Tab keyboard workflow
- confirm destructive row removal only when the row contains meaningful data, if needed

Do not add visual complexity merely for decoration.

### 15.4 Tests required for the manual statement task

At minimum cover:

- valid manual statement finalizes successfully
- two or more booking rows persist as distinct transactions
- debit/credit sign normalization
- invalid period rejected
- booking date outside period rejected
- zero amount rejected
- empty description rejected
- opening/closing balance mismatch rejected
- matching opening/closing balance accepted
- duplicate/in-content-identical manual statement does not duplicate transactions according to existing rules
- generated manual evidence goes through the normal parser/import path
- temporary source file is cleaned up on success and failure/cancellation where testable
- finalized statement is protected by existing SQLite immutability rules

If reusable UI coordinators are modified, add App tests for their race/cancellation behavior rather than attempting brittle pixel-level WinForms tests.

### 15.5 Manual smoke test

After all automated tests pass:

1. Start Finance Control.
2. Open Banking.
3. Select a test bank account.
4. Click `Manuell erfassen …`.
5. Enter an opening balance and at least three synthetic bookings: Soll, Haben, Soll.
6. Enter the mathematically matching closing balance.
7. Finalize.
8. Verify the statement appears under `Kontoauszüge` with source `Manuell`.
9. Verify all bookings appear under `Umsätze`.
10. Restart the application and verify persistence.
11. Re-enter the same synthetic statement and verify duplicate behavior.
12. Verify there is no ordinary Edit/Delete route that rewrites the finalized source data.

## 16. Preferred hardening after the immediate task

After the manual-statement task is complete and verified, prefer technical hardening already identified in the project before large unrelated feature growth:

- document-archive recovery/reconciliation for file-success/database-failure boundaries
- migration checksums / stronger immutable-migration verification
- precise SQLite constraint-to-domain error mapping
- pagination/search projections and removal of avoidable N+1 query patterns
- broader use of request cancellation/generation guards for asynchronous WinForms screens
- continued regression coverage for Create/Edit UI races

For new product features after hardening, follow `docs/roadmap/060_Roadmap.md` and the latest approved project documentation rather than inventing a new roadmap in code.

## 17. Definition of done for Codex

A task is not done merely because the code compiles.

A complete Codex result should leave the repository in a state where another developer can understand and verify the change:

- implementation is complete and integrated
- architecture boundaries remain intact
- new/changed public code is documented appropriately
- important non-obvious code has explanatory comments
- schema changes have migrations and persistence tests
- real regression cases have regression tests
- Release build succeeds with warnings as errors
- all tests pass
- manual smoke-test instructions are provided for UI changes
- documentation is updated if user-visible behavior or operating procedure changed
- `git diff --check` is clean
- no real financial/personal data is added

When in doubt, preserve financial traceability and historical evidence over convenience.
