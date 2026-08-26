# SASD Finance Control – Milestone 3 SQLite Schema

## Migration 2

Milestone 3 adds two tables to the existing Milestone 2 database.

## `documents`

Stores metadata for immutable archive files.

```sql
CREATE TABLE IF NOT EXISTS documents (
    id TEXT NOT NULL PRIMARY KEY,
    document_type TEXT NOT NULL,
    original_file_name TEXT NOT NULL,
    stored_file_name TEXT NOT NULL,
    mime_type TEXT NOT NULL,
    file_size INTEGER NOT NULL CHECK (file_size > 0),
    sha256_hash TEXT NOT NULL COLLATE NOCASE,
    storage_path TEXT NOT NULL,
    document_date TEXT NULL,
    source TEXT NULL,
    notes TEXT NULL,
    is_immutable INTEGER NOT NULL DEFAULT 1 CHECK (is_immutable = 1),
    imported_at_utc TEXT NOT NULL,
    metadata_updated_at_utc TEXT NOT NULL,
    CONSTRAINT uq_documents_sha256 UNIQUE (sha256_hash),
    CONSTRAINT uq_documents_storage_path UNIQUE (storage_path)
);
```

Indexes:

```sql
CREATE INDEX IF NOT EXISTS ix_documents_type
    ON documents (document_type);

CREATE INDEX IF NOT EXISTS ix_documents_document_date
    ON documents (document_date);

CREATE INDEX IF NOT EXISTS ix_documents_imported_at
    ON documents (imported_at_utc);
```

### Important rules

- `id` is a GUID serialized in canonical `D` format.
- `sha256_hash` is the unique content identity.
- `storage_path` is relative to the configured document archive root.
- `is_immutable` is constrained to `1`.
- file content identity is not updated after insertion.
- descriptive metadata can be updated separately.

## `document_links`

Stores semantic relationships from a document to another business object.

```sql
CREATE TABLE IF NOT EXISTS document_links (
    id TEXT NOT NULL PRIMARY KEY,
    document_id TEXT NOT NULL,
    linked_entity_type TEXT NOT NULL,
    linked_entity_id TEXT NOT NULL,
    created_at_utc TEXT NOT NULL,
    CONSTRAINT fk_document_links_document
        FOREIGN KEY (document_id) REFERENCES documents(id) ON DELETE RESTRICT,
    CONSTRAINT uq_document_links_target
        UNIQUE (document_id, linked_entity_type, linked_entity_id)
);
```

Indexes:

```sql
CREATE INDEX IF NOT EXISTS ix_document_links_document
    ON document_links (document_id);

CREATE INDEX IF NOT EXISTS ix_document_links_target
    ON document_links (linked_entity_type, linked_entity_id);
```

### Why there is no foreign key for `linked_entity_id`

The target is intentionally polymorphic. A single SQLite foreign key cannot point to different future tables depending on `linked_entity_type`.

Milestone 3 validates exposed supplier links in the Application layer. Later bounded contexts can add target-specific validation as they are implemented.

## Migration compatibility

Migration `1` remains unchanged. Existing Milestone 2 databases receive migration `2` once through `schema_migrations`.

The initializer remains idempotent: running startup repeatedly does not recreate or reapply an already registered migration.
