# Datenmodell und Tabellenentwurf – SASD Finance Control

## 1. Ziel

Das Datenmodell soll Banktransaktionen, Lieferanten, Verträge, Bestellungen, Rechnungen und Dokumente sauber trennen und dennoch miteinander verknüpfbar machen.

## 2. Kernprinzip

Importierte Bankdaten bleiben unverändert. Fachliche Anreicherungen werden separat gespeichert.

## 3. Tabellenübersicht

| Bereich | Tabellen |
|---|---|
| Stammdaten | suppliers, categories, bank_accounts |
| Banking | bank_statements, bank_transactions |
| Verträge | contracts, expected_payments |
| Beschaffung | purchase_orders, purchase_order_items |
| Rechnungen | invoices, invoice_payment_allocations |
| Dokumente | documents, document_links |
| Audit | audit_log |
| System | app_settings |

## 4. Beispieltabellen

### suppliers

```sql
CREATE TABLE suppliers (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    supplier_name TEXT NOT NULL,
    legal_name TEXT,
    supplier_type TEXT NOT NULL,
    street TEXT,
    postal_code TEXT,
    city TEXT,
    country TEXT,
    vat_id TEXT,
    tax_number TEXT,
    website TEXT,
    email TEXT,
    phone TEXT,
    contact_person TEXT,
    default_payment_term_days INTEGER,
    notes TEXT,
    is_active INTEGER NOT NULL DEFAULT 1,
    created_at TEXT NOT NULL,
    updated_at TEXT
);
```

### bank_transactions

```sql
CREATE TABLE bank_transactions (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    bank_statement_id INTEGER NOT NULL,
    booking_date TEXT NOT NULL,
    value_date TEXT,
    amount NUMERIC NOT NULL,
    currency_code TEXT NOT NULL DEFAULT 'EUR',
    direction TEXT NOT NULL,
    raw_description TEXT NOT NULL,
    counterparty_name TEXT,
    counterparty_iban TEXT,
    mandate_reference TEXT,
    end_to_end_id TEXT,
    bank_reference TEXT,
    transaction_hash TEXT NOT NULL UNIQUE,
    is_reversal INTEGER NOT NULL DEFAULT 0,
    created_at TEXT NOT NULL
);
```

## 5. Spätere Erweiterungen

- customers
- projects
- assets
- inventory_items
- stock_movements
- accounting_exports
