# Milestone 4 SQLite Schema

## Migration

Milestone 4 adds database migration `3`.

Migrations 1 and 2 remain unchanged.

## `bank_statements`

Represents one immutable imported source statement for one configured local bank account.

Important columns:

| Column | Purpose |
|---|---|
| `id` | GUID statement id |
| `bank_account_id` | local bank-account master-data id |
| `source_file_name` | original user-facing filename |
| `file_sha256` | SHA-256 over the exact source bytes |
| `import_source` | importer label (`CSV`) |
| `original_document_id` | Milestone 3 archive document |
| `period_from` / `period_to` | inferred booking-date range |
| `statement_number` | reserved optional source number |
| `opening_balance` / `closing_balance` | exact invariant decimal strings when detected |
| `currency_code` | statement/account currency |
| `imported_at_utc` | immutable import timestamp |

Unique source constraint:

```text
UNIQUE(bank_account_id, file_sha256)
```

## `bank_transactions`

Represents one immutable real bank movement as normalized from the source data.

Important columns:

| Column | Purpose |
|---|---|
| `id` | integer persistence id |
| `bank_account_id` | account on which the movement occurred |
| `booking_date` | bank booking date |
| `value_date` | optional value date |
| `amount_decimal` | authoritative exact decimal text |
| `currency_code` | transaction currency |
| `direction` | canonical `debit` or `credit` |
| `raw_description` | decoded source description, not trimmed by the Domain entity |
| `counterparty_name` | optional source counterparty |
| `counterparty_iban` | optional source counterparty account |
| `mandate_reference` | optional SEPA mandate reference |
| `end_to_end_id` | optional SEPA end-to-end identifier |
| `bank_reference` | optional bank/source reference |
| `transaction_hash` | unique SHA-256 duplicate fingerprint |
| `is_reversal` | source reversal/storno flag |
| `imported_at_utc` | first import timestamp |

`transaction_hash` is globally unique because the hash input itself contains the local bank-account id.

## `bank_statement_transactions`

Join table between statement source imports and immutable transactions.

```text
bank_statement_id
bank_transaction_id
source_row_number
```

Primary key:

```text
(bank_statement_id, source_row_number)
```

Additional uniqueness:

```text
(bank_statement_id, bank_transaction_id)
```

This structure allows different statement files to reference one real transaction without copying it.

## Document relationship

`bank_statements.original_document_id` is a foreign key to `documents`.

In addition, the Banking repository creates the already-defined semantic Milestone 3 relation:

```text
DocumentLinkTargetType.BankStatement
```

so the archive UI can show that the archived source file belongs to a Banking statement.

## Database-enforced immutability

All financial/document foreign keys use restrictive behavior. In addition, migration 3 creates six SQLite triggers that reject `UPDATE` and `DELETE` operations on:

- `bank_statements`
- `bank_transactions`
- `bank_statement_transactions`

Milestone 4 therefore enforces source-data immutability even if a future code path accidentally issues direct modification SQL. There is intentionally no supported delete operation for imported bank data.

## Future Milestone 5 tables

Supplier/category/invoice/contract assignments are deliberately absent from this migration.

They should be represented by separate enrichment/assignment tables so source banking values stay immutable.
