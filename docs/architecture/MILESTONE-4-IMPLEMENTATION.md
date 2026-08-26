# Milestone 4 – Banking Implementation

## Status

Implemented as the Phase 4 foundation for immutable bank-statement and transaction handling.

## Architectural objective

Milestone 4 turns the central finance-control principle into executable code:

> The bank statement is the Single Point of Truth for actual cash movement.

The imported source values are therefore immutable. Supplier, invoice, contract, category, project or cost-center relationships are later enrichments and must not rewrite bank-originated data.

## Main flow

```text
CSV source file
      |
      v
IBankStatementFileImporter
      |
      +--> strict parsing / normalization / preview
      |
      v
BankingService
      |
      +--> SHA-256 transaction fingerprints
      +--> duplicate preview
      +--> archive original file through Milestone 3
      |
      v
IBankingRepository
      |
      +--> BankStatement
      +--> BankTransaction
      +--> BankStatementTransaction
      +--> DocumentLink(BankStatement)
      |
      v
SQLite
```

## Separation of responsibilities

### Domain

`BankStatement` and the enriched `BankTransaction` are immutable imported-domain objects.

The Domain layer knows nothing about:

- CSV
- SQLite
- WinForms
- document storage implementation
- supplier/category assignment

### Application

`BankingService` owns the use-case orchestration:

- validate the selected local bank account
- ask an import adapter to parse the file
- build deterministic transaction fingerprints
- query known fingerprints
- produce a preview
- archive the exact source bytes
- create immutable statement/transaction entities
- hand the complete persistence batch to `IBankingRepository`

`IBankStatementFileImporter` is an Application port. This prevents the Application project from depending on the concrete CSV adapter.

### Import adapter

`CsvBankStatementFileImporter` implements the Application port.

It is deliberately strict for mandatory financial fields. A malformed or ambiguous booking date/amount is an import error, not a value to guess.

The adapter recognizes common German/English column aliases without introducing a bank-specific dependency into the Domain or Application layers. Delimiter detection scans the first logical records so bank-specific metadata/preamble lines may precede the actual header. When an export provides an absolute amount plus an explicit Soll/Haben indicator, the adapter derives the normalized sign from that indicator and adds a preview warning if the sign had to be adjusted.

### Infrastructure

`SqliteBankingRepository` owns the atomic SQLite persistence of:

- statement
- new or reused transactions
- statement-to-transaction rows
- semantic Milestone 3 document link

The transaction graph is committed in one SQLite transaction.

### WinForms

The existing Banking navigation target now opens a workspace with:

- transaction list/filtering
- statement list
- CSV preview/confirmation dialog
- existing bank-account master-data view

The UI does not implement financial business logic itself.

## Statement/transaction cardinality

The original draft data model used:

```text
BankStatement 1 ---> n BankTransaction
```

Milestone 4 intentionally uses:

```text
BankStatement n ---> m BankTransaction
```

through `bank_statement_transactions`.

Reason: a bank may export overlapping ranges. A monthly export and a later quarterly export can legitimately contain the same real cash movement. Finance Control should preserve both statement source files while representing the real transaction only once.

## Duplicate strategy

### Statement duplicate

The pair

```text
(bank_account_id, file_sha256)
```

is unique.

The same bytes cannot accidentally be imported twice for the same local account.

### Transaction duplicate

A SHA-256 fingerprint includes:

- local bank-account id
- booking date
- value date
- decimal amount
- currency
- debit/credit direction
- decoded source description
- counterparty name
- counterparty IBAN/reference
- mandate reference
- end-to-end id
- bank reference
- reversal flag
- occurrence number for otherwise identical rows

Including the local account prevents an identical-looking payment on two different SASD accounts from collapsing into one transaction.

The occurrence number solves the common case where the same statement legitimately contains two otherwise byte-identical booking rows.

### Known limitation

No local heuristic can prove the identity of two bank transactions when the bank supplies no unique reference and all visible fields are identical. The occurrence mechanism is deterministic for stable exports, but later importer adapters (CAMT etc.) should prefer bank-supplied identifiers where available.

This limitation is documented rather than hidden.

## Exact money representation

SQLite dynamically stores `NUMERIC` values as integer or floating-point representations depending on content. Milestone 4 avoids using binary floating point as the authoritative financial value.

`decimal` values are written with invariant `G29` formatting to text columns:

```text
amount_decimal
opening_balance
closing_balance
```

and restored into .NET `decimal`.

This preserves the exact .NET decimal value. Later reporting/query optimization can add derived numeric/index columns without changing the authoritative representation.

## Source preservation

The source CSV is imported through the Milestone 3 document archive before the Banking batch is committed.

The statement stores `original_document_id` and the repository also creates a semantic `DocumentLinkTargetType.BankStatement` relation.

If the Banking commit fails after the source was archived, retrying is safe because the archive is content-addressed and reuses identical bytes.

## Immutability boundary

There are intentionally no repository `Update` or `Delete` methods for:

- bank statements
- bank transactions
- statement/transaction source-row relations

Migration 3 additionally installs SQLite `BEFORE UPDATE` and `BEFORE DELETE` triggers for all three Banking source tables. This makes immutability a database invariant rather than relying only on application discipline. A future accidental SQL update therefore fails loudly instead of rewriting imported financial truth.

Later modules must add separate association tables for enrichment.

## Milestone 5 preparation

The Banking entity model is intentionally not polluted with nullable columns such as:

```text
supplier_id
category_id
invoice_id
contract_id
project_id
cost_center_id
```

Milestone 5 can therefore implement auditable many-to-many assignments without rewriting imported financial source data.
