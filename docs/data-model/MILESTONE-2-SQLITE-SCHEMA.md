# SASD Finance Control – SQLite Schema Milestone 2

## Überblick

Milestone 2 führt die erste produktive SQLite-Schema-Version ein.

```text
schema_migrations
number_sequences
suppliers
categories
bank_accounts
```

## `schema_migrations`

| Spalte | Typ | Bedeutung |
|---|---|---|
| `version` | INTEGER PK | Fortlaufende Schema-Version |
| `name` | TEXT | Beschreibung der Migration |
| `applied_at_utc` | TEXT | ISO-8601-Zeitpunkt |

## `number_sequences`

| Spalte | Typ | Bedeutung |
|---|---|---|
| `sequence_name` | TEXT PK | Name der Nummernfolge |
| `current_value` | INTEGER | Letzter reservierter Wert |

Milestone 2 nutzt `supplier` für sichtbare Lieferantennummern.

## `suppliers`

Wesentliche Felder:

- `id` – technische GUID
- `supplier_number` – sichtbare SASD-Lieferantennummer, eindeutig
- `supplier_name`
- `supplier_type`
- `contact_person`
- `email`
- `phone`
- `website`
- `street`
- `postal_code`
- `city`
- `country_code`
- `tax_id`
- `customer_number`
- `payment_terms_days`
- `notes`
- `is_active`
- `created_at_utc`
- `updated_at_utc`

Es gibt bewusst keinen Foreign Key zu Vertrag/Rechnung/Bestellung, weil diese Domänen in Milestone 2 noch nicht existieren.

## `categories`

Wesentliche Felder:

- `id` – technische GUID
- `name`
- `normalized_name` – für deterministische Eindeutigkeit
- `description`
- `parent_id` – Self-Reference auf `categories.id`
- `is_active`
- `created_at_utc`
- `updated_at_utc`

Ein Unique-Index verhindert doppelte Namen unter demselben Parent. Für Hauptkategorien wird `NULL` im Index als ein gemeinsamer Root-Kontext behandelt.

Die Datenbank verhindert direkte Self-Parents; die Application-Schicht verhindert zusätzlich indirekte Zyklen über mehrere Ebenen.

## `bank_accounts`

Wesentliche Felder:

- `id` – technische GUID
- `display_name`
- `bank_name`
- `account_holder`
- `iban` – normalisiert, eindeutig
- `bic`
- `currency_code`
- `notes`
- `is_active`
- `created_at_utc`
- `updated_at_utc`

Es werden **keine** Zugangsdaten gespeichert.

## Persistenzprinzipien

- keine physischen Deletes im Milestone-2-Use-Case
- Foreign Keys aktiviert
- SQL parameterisiert
- WAL-Journalmodus
- `synchronous = FULL`
- Schemaänderungen ausschließlich über fortlaufende Migrationen

## Reservierte spätere Konzepte

Nicht mit Kategorien vermischen:

- Projects
- Cost Centers
- Invoice Line Allocations
- Assets
- Contracts
- Orders
- Invoices
- Immutable Bank Transactions

Damit bleibt die spätere Kosten- und Projektzuordnung auf Rechnungspositionsebene fachlich sauber modellierbar.
