# SASD Finance Control – Milestone 5 SQLite Schema

## Migration 4: Zahlungszuordnung

Milestone 5 ergänzt genau eine neue fachliche Tabelle. Die vorhandenen Banking-Tabellen aus Milestone 4 bleiben unverändert.

```sql
CREATE TABLE bank_transaction_assignments (
    bank_transaction_id INTEGER NOT NULL PRIMARY KEY,
    supplier_id TEXT NULL,
    category_id TEXT NULL,
    resolution_status TEXT NOT NULL
        CHECK (resolution_status IN ('unresolved', 'resolved', 'ignored')),
    note TEXT NULL CHECK (note IS NULL OR length(note) <= 2000),
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL,

    FOREIGN KEY (bank_transaction_id)
        REFERENCES bank_transactions(id) ON DELETE RESTRICT,

    FOREIGN KEY (supplier_id)
        REFERENCES suppliers(id) ON DELETE RESTRICT,

    FOREIGN KEY (category_id)
        REFERENCES categories(id) ON DELETE RESTRICT,

    CHECK (
        resolution_status <> 'resolved'
        OR supplier_id IS NOT NULL
        OR category_id IS NOT NULL
    ),

    CHECK (
        resolution_status <> 'ignored'
        OR (supplier_id IS NULL AND category_id IS NULL)
    )
);
```

## Kardinalitäten

```text
BankTransaction 1 ───── 0..1 PaymentAssignment
                           │
                           ├──── 0..1 Supplier
                           │
                           └──── 0..1 Category
```

Die Banktransaktion selbst bleibt unveränderlich.

## Warum 0..1 Lieferant und 0..1 Kategorie?

Milestone 5 bildet die **Klärung einer tatsächlichen Bankbewegung** ab. Ein einzelner Zahlungsvorgang besitzt typischerweise einen Geschäftspartner und eine primäre Finanzkategorie.

Das ist bewusst nicht dasselbe wie die spätere Verteilung einzelner Rechnungspositionen auf mehrere Projekte/Kostenstellen. Dafür wird ein separates Allokationsmodell im Rechnungs-/Controlling-Kontext verwendet.

## Status

| Wert | Bedeutung |
|---|---|
| `unresolved` | Zahlung benötigt noch Prüfung oder ist nur teilweise klassifiziert |
| `resolved` | Prüfung abgeschlossen; mindestens Lieferant oder Kategorie vorhanden |
| `ignored` | bewusst außerhalb des aktuellen Klärungs-/Kostenworkflows |

Eine Banktransaktion ohne Zeile in `bank_transaction_assignments` wird von der Anwendung ebenfalls als `unresolved` behandelt.

## Indizes

- `ix_bank_transaction_assignments_supplier`
- `ix_bank_transaction_assignments_category`
- `ix_bank_transaction_assignments_status`

## Datenbankschutz

### Kein physisches Löschen

`trg_bank_transaction_assignments_no_delete` verhindert `DELETE`.

Dadurch kann eine geklärte Zahlung nicht durch einen versehentlichen Repository- oder SQL-Fehler vollständig aus der Interpretationsebene verschwinden.

### Stabile Identität

`trg_bank_transaction_assignments_identity` verhindert die nachträgliche Änderung von:

- `bank_transaction_id`
- `created_at_utc`

Änderbar bleiben:

- `supplier_id`
- `category_id`
- `resolution_status`
- `note`
- `updated_at_utc`

## Spätere Erweiterungen

Sobald echte Fachaggregate vorhanden sind, werden separate, typisierte Beziehungen ergänzt, z. B.:

- Rechnung ↔ Banktransaktion mit Teilbeträgen
- Vertrag ↔ Zahlung
- Bestellung ↔ Zahlung

Für Rechnungen ist weiterhin eine eigene Allocation-Tabelle vorgesehen, damit Teilzahlungen und mehrere Rechnungen pro Bankbewegung sauber abgebildet werden können.
