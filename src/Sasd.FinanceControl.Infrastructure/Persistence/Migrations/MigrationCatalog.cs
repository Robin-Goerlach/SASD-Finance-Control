namespace Sasd.FinanceControl.Infrastructure.Persistence.Migrations;

/// <summary>
/// Central catalog of database migrations shipped with the application.
/// </summary>
public static class MigrationCatalog
{
    /// <summary>Gets all migrations in ascending version order.</summary>
    public static IReadOnlyList<DatabaseMigration> All { get; } =
    [
        new DatabaseMigration(
            1,
            "Milestone 2 master data",
            """
            CREATE TABLE IF NOT EXISTS number_sequences (
                sequence_name TEXT NOT NULL PRIMARY KEY,
                current_value INTEGER NOT NULL CHECK (current_value >= 0)
            );

            CREATE TABLE IF NOT EXISTS suppliers (
                id TEXT NOT NULL PRIMARY KEY,
                supplier_number TEXT NOT NULL COLLATE NOCASE,
                supplier_name TEXT NOT NULL,
                supplier_type TEXT NOT NULL,
                contact_person TEXT NULL,
                email TEXT NULL,
                phone TEXT NULL,
                website TEXT NULL,
                street TEXT NULL,
                postal_code TEXT NULL,
                city TEXT NULL,
                country_code TEXT NULL,
                tax_id TEXT NULL,
                customer_number TEXT NULL,
                payment_terms_days INTEGER NULL CHECK (payment_terms_days BETWEEN 0 AND 365),
                notes TEXT NULL,
                is_active INTEGER NOT NULL CHECK (is_active IN (0, 1)),
                created_at_utc TEXT NOT NULL,
                updated_at_utc TEXT NOT NULL,
                CONSTRAINT uq_suppliers_supplier_number UNIQUE (supplier_number)
            );

            CREATE INDEX IF NOT EXISTS ix_suppliers_name
                ON suppliers (supplier_name COLLATE NOCASE);
            CREATE INDEX IF NOT EXISTS ix_suppliers_active
                ON suppliers (is_active);

            CREATE TABLE IF NOT EXISTS categories (
                id TEXT NOT NULL PRIMARY KEY,
                name TEXT NOT NULL,
                normalized_name TEXT NOT NULL,
                description TEXT NULL,
                parent_id TEXT NULL,
                is_active INTEGER NOT NULL CHECK (is_active IN (0, 1)),
                created_at_utc TEXT NOT NULL,
                updated_at_utc TEXT NOT NULL,
                CONSTRAINT fk_categories_parent
                    FOREIGN KEY (parent_id) REFERENCES categories(id) ON DELETE RESTRICT,
                CONSTRAINT ck_categories_not_self_parent CHECK (parent_id IS NULL OR parent_id <> id)
            );

            CREATE UNIQUE INDEX IF NOT EXISTS ux_categories_parent_name
                ON categories (COALESCE(parent_id, ''), normalized_name);
            CREATE INDEX IF NOT EXISTS ix_categories_parent
                ON categories (parent_id);
            CREATE INDEX IF NOT EXISTS ix_categories_active
                ON categories (is_active);

            CREATE TABLE IF NOT EXISTS bank_accounts (
                id TEXT NOT NULL PRIMARY KEY,
                display_name TEXT NOT NULL,
                bank_name TEXT NOT NULL,
                account_holder TEXT NOT NULL,
                iban TEXT NOT NULL COLLATE NOCASE,
                bic TEXT NULL,
                currency_code TEXT NOT NULL,
                notes TEXT NULL,
                is_active INTEGER NOT NULL CHECK (is_active IN (0, 1)),
                created_at_utc TEXT NOT NULL,
                updated_at_utc TEXT NOT NULL,
                CONSTRAINT uq_bank_accounts_iban UNIQUE (iban)
            );

            CREATE INDEX IF NOT EXISTS ix_bank_accounts_display_name
                ON bank_accounts (display_name COLLATE NOCASE);
            CREATE INDEX IF NOT EXISTS ix_bank_accounts_active
                ON bank_accounts (is_active);
            """),
        new DatabaseMigration(
            2,
            "Milestone 3 document archive",
            """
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

            CREATE INDEX IF NOT EXISTS ix_documents_type
                ON documents (document_type);
            CREATE INDEX IF NOT EXISTS ix_documents_document_date
                ON documents (document_date);
            CREATE INDEX IF NOT EXISTS ix_documents_imported_at
                ON documents (imported_at_utc);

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

            CREATE INDEX IF NOT EXISTS ix_document_links_document
                ON document_links (document_id);
            CREATE INDEX IF NOT EXISTS ix_document_links_target
                ON document_links (linked_entity_type, linked_entity_id);
            """),
    ];
}
