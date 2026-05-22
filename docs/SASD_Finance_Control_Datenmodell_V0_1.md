# Datenmodell und Tabellenentwurf  
# SASD Finance Control  
## Fachliches und technisches Datenmodell für die V1-Architektur

**Dokumenttyp:** Datenmodell / Tabellenentwurf  
**Version:** 0.1  
**Status:** Architekturentwurf  
**Projekt:** SASD Finance Control

---

# 1. Einleitung

Dieses Dokument beschreibt das fachliche und technische Datenmodell für die erste Version von SASD Finance Control.

Das Ziel des Datenmodells ist:

- saubere fachliche Trennung
- langfristige Erweiterbarkeit
- nachvollziehbare Geldflüsse
- revisionsnahe Dokumentation
- spätere ERP-nahe Erweiterbarkeit
- gute Wartbarkeit
- klare Verantwortlichkeiten der Tabellen

---

# 2. Architekturprinzipien

## 2.1 Kontoauszug als Primärquelle

Importierte Bankdaten gelten als unveränderliche Wahrheit.

Originaldaten dürfen nicht überschrieben werden.

---

## 2.2 Fachliche Anreicherung getrennt speichern

Kategorien, Kommentare und Zuordnungen werden getrennt von den Originaldaten gespeichert.

---

## 2.3 Keine stillen Löschungen

Datensätze sollen bevorzugt logisch deaktiviert statt physisch gelöscht werden.

---

## 2.4 Erweiterbarkeit

Das Datenmodell soll spätere Erweiterungen ermöglichen:

- CRM
- ERP
- Lagerverwaltung
- Inventarverwaltung
- Projektkostenrechnung
- Asset-Management
- DATEV-nahe Exporte

---

# 3. Technologische Grundlagen

## 3.1 V1-Datenbank

Empfohlen:

- SQLite

Später möglich:

- PostgreSQL
- MariaDB
- MS SQL Server

---

## 3.2 ID-Strategie

Primärschlüssel:

```text
INTEGER PRIMARY KEY AUTOINCREMENT
```

Später optional:

- UUID
- GUID

---

# 4. Tabellenübersicht

## Kernbereiche

| Bereich | Tabellen |
|---|---|
| Stammdaten | suppliers, categories, bank_accounts |
| Banking | bank_statements, bank_transactions |
| Verträge | contracts, expected_payments |
| Beschaffung | purchase_orders, purchase_order_items |
| Rechnungen | invoices, invoice_payment_allocations |
| Dokumente | documents, document_links |
| Auswertung | transaction_categories |
| Audit | audit_log |
| System | app_settings |

---

# 5. Stammdatentabellen

# 5.1 suppliers

## Zweck

Verwaltung aller Lieferanten und Geschäftspartner.

## Tabelle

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

---

## Wichtige fachliche Regeln

- supplier_name ist Pflichtfeld
- Lieferanten werden bevorzugt deaktiviert statt gelöscht
- supplier_type soll kontrollierte Werte erhalten

---

## Beispiele supplier_type

- hosting
- hardware
- software
- telecommunication
- insurance
- landlord
- consulting
- books
- office
- other

---

# 5.2 categories

## Zweck

Kategorisierung von Kosten und Zahlungen.

## Tabelle

```sql
CREATE TABLE categories (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    category_name TEXT NOT NULL UNIQUE,

    parent_category_id INTEGER,

    description TEXT,

    is_active INTEGER NOT NULL DEFAULT 1,

    created_at TEXT NOT NULL,

    FOREIGN KEY(parent_category_id)
        REFERENCES categories(id)
);
```

---

## Ziel

Spätere Hierarchien ermöglichen.

Beispiel:

```text
IT
 ├── Hardware
 ├── Software
 └── Hosting
```

---

# 5.3 bank_accounts

## Zweck

Verwaltung geschäftlicher Bankkonten.

## Tabelle

```sql
CREATE TABLE bank_accounts (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    account_name TEXT NOT NULL,

    bank_name TEXT NOT NULL,

    iban TEXT,
    bic TEXT,

    currency_code TEXT NOT NULL DEFAULT 'EUR',

    opening_balance NUMERIC,

    is_active INTEGER NOT NULL DEFAULT 1,

    notes TEXT,

    created_at TEXT NOT NULL
);
```

---

# 6. Banking-Modul

# 6.1 bank_statements

## Zweck

Speicherung importierter Kontoauszüge.

## Tabelle

```sql
CREATE TABLE bank_statements (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    bank_account_id INTEGER NOT NULL,

    statement_number TEXT,
    sheet_number TEXT,

    period_from TEXT,
    period_to TEXT,

    opening_balance NUMERIC,
    closing_balance NUMERIC,

    import_source TEXT,

    original_document_id INTEGER,

    import_hash TEXT NOT NULL,

    imported_at TEXT NOT NULL,

    FOREIGN KEY(bank_account_id)
        REFERENCES bank_accounts(id),

    FOREIGN KEY(original_document_id)
        REFERENCES documents(id)
);
```

---

## Wichtig

- import_hash verhindert doppelte Importe
- Originaldokument bleibt erhalten

---

# 6.2 bank_transactions

## Zweck

Speicherung einzelner Kontobewegungen.

## Tabelle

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

    created_at TEXT NOT NULL,

    FOREIGN KEY(bank_statement_id)
        REFERENCES bank_statements(id)
);
```

---

## direction

Mögliche Werte:

- incoming
- outgoing

---

## Wichtige Regeln

- raw_description bleibt unverändert
- transaction_hash verhindert Dubletten
- Originaldaten werden nicht überschrieben

---

# 7. Vertragsmodul

# 7.1 contracts

## Zweck

Verwaltung wiederkehrender Verpflichtungen.

## Tabelle

```sql
CREATE TABLE contracts (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    supplier_id INTEGER NOT NULL,

    contract_name TEXT NOT NULL,

    contract_number TEXT,

    contract_type TEXT NOT NULL,

    start_date TEXT,
    end_date TEXT,

    auto_renewal INTEGER NOT NULL DEFAULT 0,

    cancellation_period_value INTEGER,
    cancellation_period_unit TEXT,

    next_cancellation_deadline TEXT,

    billing_cycle TEXT,

    expected_amount NUMERIC,

    currency_code TEXT NOT NULL DEFAULT 'EUR',

    payment_method TEXT,

    contract_document_id INTEGER,

    notes TEXT,

    is_active INTEGER NOT NULL DEFAULT 1,

    created_at TEXT NOT NULL,

    FOREIGN KEY(supplier_id)
        REFERENCES suppliers(id),

    FOREIGN KEY(contract_document_id)
        REFERENCES documents(id)
);
```

---

## billing_cycle Beispiele

- monthly
- quarterly
- yearly

---

# 7.2 expected_payments

## Zweck

Erwartete Zahlungen aus Verträgen.

## Tabelle

```sql
CREATE TABLE expected_payments (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    contract_id INTEGER NOT NULL,

    expected_date TEXT NOT NULL,

    expected_amount NUMERIC NOT NULL,

    actual_transaction_id INTEGER,

    status TEXT NOT NULL,

    variance_amount NUMERIC,

    notes TEXT,

    FOREIGN KEY(contract_id)
        REFERENCES contracts(id),

    FOREIGN KEY(actual_transaction_id)
        REFERENCES bank_transactions(id)
);
```

---

## status Beispiele

- expected
- matched
- missing
- variance

---

# 8. Beschaffungsmodul

# 8.1 purchase_orders

## Zweck

Verwaltung von Bestellungen.

## Tabelle

```sql
CREATE TABLE purchase_orders (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    supplier_id INTEGER NOT NULL,

    purchase_order_number TEXT,

    order_date TEXT NOT NULL,

    expected_delivery_date TEXT,

    status TEXT NOT NULL,

    total_net NUMERIC,
    total_vat NUMERIC,
    total_gross NUMERIC,

    currency_code TEXT NOT NULL DEFAULT 'EUR',

    business_purpose TEXT,

    notes TEXT,

    created_at TEXT NOT NULL,

    FOREIGN KEY(supplier_id)
        REFERENCES suppliers(id)
);
```

---

# 8.2 purchase_order_items

## Zweck

Positionen innerhalb einer Bestellung.

## Tabelle

```sql
CREATE TABLE purchase_order_items (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    purchase_order_id INTEGER NOT NULL,

    item_name TEXT NOT NULL,

    description TEXT,

    quantity NUMERIC NOT NULL,

    unit_price_net NUMERIC,

    vat_rate NUMERIC,

    total_net NUMERIC,

    category_id INTEGER,

    asset_candidate INTEGER NOT NULL DEFAULT 0,

    inventory_candidate INTEGER NOT NULL DEFAULT 0,

    FOREIGN KEY(purchase_order_id)
        REFERENCES purchase_orders(id),

    FOREIGN KEY(category_id)
        REFERENCES categories(id)
);
```

---

# 9. Rechnungsmodul

# 9.1 invoices

## Zweck

Verwaltung von Eingangsrechnungen.

## Tabelle

```sql
CREATE TABLE invoices (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    supplier_id INTEGER NOT NULL,

    invoice_number TEXT NOT NULL,

    invoice_date TEXT NOT NULL,

    service_date_from TEXT,
    service_date_to TEXT,

    due_date TEXT,

    net_amount NUMERIC,
    vat_amount NUMERIC,
    gross_amount NUMERIC,

    currency_code TEXT NOT NULL DEFAULT 'EUR',

    invoice_type TEXT,

    e_invoice_format TEXT,

    invoice_document_id INTEGER,

    status TEXT NOT NULL,

    notes TEXT,

    created_at TEXT NOT NULL,

    FOREIGN KEY(supplier_id)
        REFERENCES suppliers(id),

    FOREIGN KEY(invoice_document_id)
        REFERENCES documents(id)
);
```

---

## status Beispiele

- received
- approved
- partially_paid
- paid
- rejected
- cancelled

---

# 9.2 invoice_payment_allocations

## Zweck

Zuordnung von Zahlungen zu Rechnungen.

## Tabelle

```sql
CREATE TABLE invoice_payment_allocations (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    invoice_id INTEGER NOT NULL,

    bank_transaction_id INTEGER NOT NULL,

    allocated_amount NUMERIC NOT NULL,

    allocated_at TEXT NOT NULL,

    allocation_note TEXT,

    FOREIGN KEY(invoice_id)
        REFERENCES invoices(id),

    FOREIGN KEY(bank_transaction_id)
        REFERENCES bank_transactions(id)
);
```

---

## Ziel

Teilzahlungen ermöglichen.

---

# 10. Dokumentenmodul

# 10.1 documents

## Zweck

Zentrale Dokumentenablage.

## Tabelle

```sql
CREATE TABLE documents (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    document_type TEXT NOT NULL,

    original_file_name TEXT NOT NULL,

    stored_file_name TEXT NOT NULL,

    mime_type TEXT,

    file_size INTEGER,

    sha256_hash TEXT NOT NULL,

    storage_path TEXT NOT NULL,

    document_date TEXT,

    source TEXT,

    is_immutable INTEGER NOT NULL DEFAULT 1,

    created_at TEXT NOT NULL
);
```

---

## document_type Beispiele

- invoice
- contract
- bank_statement
- order
- delivery_note
- warranty
- email
- offer
- cancellation

---

# 10.2 document_links

## Zweck

Flexible Verknüpfung von Dokumenten.

## Tabelle

```sql
CREATE TABLE document_links (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    document_id INTEGER NOT NULL,

    linked_entity_type TEXT NOT NULL,

    linked_entity_id INTEGER NOT NULL,

    created_at TEXT NOT NULL,

    FOREIGN KEY(document_id)
        REFERENCES documents(id)
);
```

---

## linked_entity_type Beispiele

- supplier
- contract
- invoice
- purchase_order
- transaction

---

# 11. Kategorisierung

# 11.1 transaction_categories

## Zweck

Zuordnung von Kategorien zu Transaktionen.

## Tabelle

```sql
CREATE TABLE transaction_categories (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    bank_transaction_id INTEGER NOT NULL,

    category_id INTEGER NOT NULL,

    assigned_at TEXT NOT NULL,

    assigned_by TEXT,

    FOREIGN KEY(bank_transaction_id)
        REFERENCES bank_transactions(id),

    FOREIGN KEY(category_id)
        REFERENCES categories(id)
);
```

---

# 12. Audit-Modul

# 12.1 audit_log

## Zweck

Nachvollziehbarkeit fachlicher Änderungen.

## Tabelle

```sql
CREATE TABLE audit_log (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    event_time TEXT NOT NULL,

    user_name TEXT,

    action_type TEXT NOT NULL,

    entity_type TEXT NOT NULL,

    entity_id INTEGER NOT NULL,

    old_value TEXT,
    new_value TEXT,

    comment TEXT
);
```

---

## Beispiele action_type

- create
- update
- deactivate
- import
- assign
- backup

---

# 13. Systemeinstellungen

# 13.1 app_settings

## Zweck

Systemweite Konfiguration.

## Tabelle

```sql
CREATE TABLE app_settings (
    id INTEGER PRIMARY KEY AUTOINCREMENT,

    setting_key TEXT NOT NULL UNIQUE,

    setting_value TEXT,

    updated_at TEXT
);
```

---

# 14. Wichtige Indizes

## Beispiele

```sql
CREATE INDEX idx_transactions_booking_date
ON bank_transactions(booking_date);

CREATE INDEX idx_transactions_counterparty
ON bank_transactions(counterparty_name);

CREATE INDEX idx_invoices_supplier
ON invoices(supplier_id);

CREATE INDEX idx_contracts_supplier
ON contracts(supplier_id);

CREATE INDEX idx_documents_hash
ON documents(sha256_hash);
```

---

# 15. Geplante spätere Tabellen

## CRM

- customers
- customer_contacts
- quotations

---

## Inventory

- inventory_items
- stock_movements
- storage_locations

---

## Assets

- assets
- warranties
- depreciation_rules

---

## Projects

- projects
- project_costs
- project_budgets

---

# 16. Fachliche Kernbeziehungen

## Wichtigste Beziehungen

```text
Supplier
 ├── Contracts
 ├── PurchaseOrders
 ├── Invoices
 └── Documents

BankStatement
 └── BankTransactions

BankTransaction
 ├── InvoicePaymentAllocations
 ├── TransactionCategories
 └── DocumentLinks

Contract
 └── ExpectedPayments

PurchaseOrder
 └── PurchaseOrderItems
```

---

# 17. Datenqualitätsregeln

## Pflichtregeln

- supplier_name darf nicht leer sein
- transaction_hash muss eindeutig sein
- import_hash muss eindeutig sein
- Dokumente erhalten SHA256-Hash
- Originaldaten werden nicht überschrieben
- Rechnungen sollen Lieferanten besitzen
- Zahlungen sollen kategorisiert werden

---

# 18. Backupstrategie

## Ziel

Datenverlust minimieren.

## V1

Backup umfasst:

- SQLite-Datenbank
- Dokumentenverzeichnis
- Konfiguration
- Logs

---

# 19. Erweiterungsstrategie

## Ziel

Das Datenmodell soll langfristig wachsen können ohne komplette Neuarchitektur.

---

## Grundsatz

Neue Module sollen:

- eigene Tabellen besitzen
- klare Verantwortlichkeiten haben
- möglichst geringe Kopplung besitzen

---

# 20. Abschlussbemerkung

Das Datenmodell ist bewusst konservativ und modular aufgebaut.

Die wichtigste Entscheidung lautet:

> Fachliche Nachvollziehbarkeit und langfristige Erweiterbarkeit sind wichtiger als maximale Funktionsmenge in Version 1.

Das Modell soll eine vertrauenswürdige Grundlage für die zukünftige Verwaltungs- und Finanzarchitektur der SASD-GmbH schaffen.
