# SASD Finance Control – Milestone 3 Implementation

## Status

Milestone 3 implements the first usable document archive on top of the stable Milestone 2 master-data foundation.

The milestone deliberately focuses on **document identity, immutable storage, SHA-256 integrity and semantic links**. It does not yet implement invoice, contract, order or bank-statement business workflows.

## Scope

Implemented in this milestone:

- managed local document archive
- SHA-256 calculation for every imported file
- content-addressed storage below the configured document directory
- duplicate-content detection
- immutable/read-only archive files
- integrity verification before opening archived content
- broad document types
- document metadata
- document search and filtering
- append-only links between documents and suppliers
- schema migration `2`
- SQLite repository for document metadata and links
- WinForms archive view and dialogs
- domain, application, infrastructure and end-to-end tests

Explicitly deferred:

- OCR
- full-text indexing
- e-invoice parsing
- contract/invoice/order bounded contexts
- bank statement import
- document deletion
- document version chains
- audit-log module
- backup/restore module

## Architectural decisions

### 1. File bytes and metadata are separate concerns

An archived file has a stable content identity:

- SHA-256 hash
- file size
- managed archive path
- stored file name

These properties are immutable after import.

Descriptive metadata may be corrected later:

- document type
- document date
- source
- notes

This permits a user to correct classification mistakes without modifying the original evidence.

### 2. Content-addressed storage

Archive files are stored using the SHA-256 digest, for example:

```text
documents/
  4f/
    8a/
      4f8a...<64 hex chars>.pdf
```

Benefits:

- user-controlled names never become archive paths
- identical content naturally converges
- the hash is visible in the storage layout
- directories remain reasonably distributed
- accidental overwrite is avoided

The original file name remains in the database for display and traceability.

### 3. Original source files are not modified

Import reads the source and copies its bytes into the managed archive. The source file stays where it was and is never renamed, deleted or marked read-only by Finance Control.

### 4. Stable import check

The source file is hashed during inspection. It is then copied to a temporary file inside the destination directory and hashed again before the temporary file is moved into its final content-addressed location.

If the source changes between inspection and copy, the second hash no longer matches and the import is rejected.

### 5. Archive files are read-only

After the final move, the archive file receives the operating-system read-only attribute.

This is a practical protection against accidental editing, not a cryptographic or privileged security boundary. SHA-256 verification remains the authoritative integrity check.

### 6. Opening requires integrity verification

The UI does not directly construct archive paths. `DocumentArchiveService.GetVerifiedOpenPathAsync()` first verifies:

- file exists
- file size matches
- SHA-256 matches

Only intact content is returned for opening through the Windows shell.

### 7. Duplicate files reuse one document record

`documents.sha256_hash` is unique.

If the same bytes are imported again, Finance Control reuses the existing document rather than creating a second copy. A new semantic link may still be appended.

Import metadata from the second attempt does not silently overwrite the existing metadata. Metadata can be reviewed/corrected explicitly in the details dialog.

### 8. Document links are append-only in Milestone 3

`document_links` provides a flexible semantic relationship.

Milestone 3 actively exposes and validates supplier links. Additional target type names are reserved for later modules:

- Contract
- Invoice
- PurchaseOrder
- BankTransaction
- BankStatement
- Asset
- Project
- CostCenter

No fake contract/invoice/order records are created yet.

The database intentionally does not create a polymorphic foreign key to future tables. The application service validates supplier links against the supplier repository.

### 9. No document deletion yet

Business evidence should not casually disappear. Milestone 3 therefore has no delete command for archived files or document records.

A future retention/audit design must define deletion, retention periods and exceptional administrative repair before destructive operations are introduced.

## Layer placement

### Domain

- `ArchivedDocument`
- `DocumentLink`
- `DocumentType`
- `DocumentLinkTargetType`

The domain owns invariants such as valid SHA-256 format, immutable content identity, valid relative storage paths and stable link identities.

### Application

- `DocumentArchiveService`
- `IDocumentRepository`
- `IDocumentStorage`
- request/result models
- document-specific exceptions

The application layer coordinates use cases without depending on WinForms, SQLite or the physical file system.

### Infrastructure

- `FileSystemDocumentStorage`
- `SqliteDocumentRepository`
- migration `2`

Infrastructure owns file IO, hashing, SQLite statements and transactions.

### WinForms host

- `DocumentArchiveView`
- `DocumentImportDialog`
- `DocumentMetadataDialog`
- `SupplierSelectionDialog`

The UI collects user intent and presents results. It does not implement hashing, archive-path calculation or database access.

## Data consistency notes

The physical file system and SQLite cannot participate in one ACID transaction. The implementation therefore uses a conservative order:

1. inspect source
2. detect known SHA-256
3. store/verify immutable bytes
4. insert database metadata and initial links transactionally

If the process fails after the content-addressed file was stored but before database insertion, an orphan archive file may remain. It is harmless because its name is content-derived and later imports can reuse it. A future maintenance/repair command can identify such orphan files.

The implementation deliberately does **not** delete the file in this failure case, because automatic deletion around partial failures would create a higher risk of destroying valid evidence.

## Security considerations

- archive paths are derived from SHA-256 rather than user file names
- relative archive paths are canonicalized and checked against path traversal
- SQL is parameterized
- file hashes are recalculated before opening
- archive bytes receive read-only protection
- no passwords, banking credentials or secrets are stored in document metadata

## Relationship to later milestones

Milestone 4 can use the document archive for original bank-statement files without changing the archive foundation.

Later contract, order and invoice modules can add semantic links to the same immutable document records. This avoids storing a separate copy of the same evidence in every bounded context.

Projects/cost centers and future invoice-line allocations remain separate concepts. A document link is evidence/context, not a cost allocation.
