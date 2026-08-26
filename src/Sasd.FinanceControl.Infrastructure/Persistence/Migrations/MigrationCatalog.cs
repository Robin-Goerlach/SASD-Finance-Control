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
    ];
}
