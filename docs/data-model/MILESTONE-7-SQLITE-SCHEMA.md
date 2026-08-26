# Milestone 7 – SQLite-Schema

## Migration 6 – Incoming invoices

Milestone 7 ergänzt die bestehende Datenbank um die Tabellen `invoices` und `invoice_lines`.

Die manuelle Kontoauszugserfassung benötigt bewusst **keine neuen Banking-Tabellen**. Nach der Finalisierung verwendet sie die bereits mit Milestone 4 eingeführten unveränderlichen Tabellen `bank_statements`, `bank_transactions` und `bank_statement_transactions`.

## Tabelle `invoices`

Wesentliche Felder:

| Feld | Zweck |
|---|---|
| `id` | stabile technische GUID |
| `invoice_number` | SASD-interne Nummer `INV-xxxxxx` |
| `supplier_id` | FK auf Lieferant |
| `external_invoice_number` | Rechnungsnummer des Lieferanten |
| `invoice_date` | Rechnungsdatum |
| `due_date` | optionale Fälligkeit |
| `service_period_from/to` | optionaler Leistungszeitraum |
| `status` | `draft`, `open`, `disputed`, `cancelled` |
| `currency_code` | dreistelliger Währungscode |
| `notes` | interne Notiz |
| `created_at_utc` | technischer Erstellzeitpunkt |
| `updated_at_utc` | letzter Änderungszeitpunkt |

### Eindeutigkeit

- `invoice_number` ist global eindeutig.
- `(supplier_id, external_invoice_number)` ist eindeutig, sofern die externe Rechnungsnummer nicht leer ist.

Damit darf ein anderer Lieferant dieselbe eigene Nummer verwenden, derselbe Lieferant jedoch nicht zweimal.

### Constraints

- Fälligkeit darf nicht vor Rechnungsdatum liegen.
- Ende des Leistungszeitraums darf nicht vor dessen Beginn liegen.
- Währung muss drei Zeichen lang sein.
- Notizen sind begrenzt.

### Trigger

- `trg_invoices_no_delete`: Rechnungen werden storniert, nicht still gelöscht.
- `trg_invoices_identity`: `id`, `invoice_number` und `created_at_utc` bleiben unveränderlich.

## Tabelle `invoice_lines`

Wesentliche Felder:

| Feld | Zweck |
|---|---|
| `id` | stabile Positions-GUID |
| `invoice_id` | FK auf Rechnung |
| `position` | laufende Position innerhalb der Rechnung |
| `description` | Positionsbeschreibung |
| `quantity_decimal` | Menge als exakter Dezimalstring |
| `unit` | optionale Einheit |
| `unit_price_net_decimal` | Netto-Einzelpreis |
| `tax_rate_percent_decimal` | USt.-Satz |
| `net_amount_decimal` | berechnetes Netto |
| `tax_amount_decimal` | berechnete Steuer |
| `gross_amount_decimal` | berechnetes Brutto |

### Geld-/Dezimalwerte

Wie bei den Banking-Beträgen werden relevante Dezimalwerte nicht als binäres SQLite-`REAL` gespeichert, sondern invariant als Dezimalstrings. Dadurch entstehen beim Roundtrip keine binären Floating-Point-Abweichungen.

### Constraints

- Position > 0
- Beschreibung nicht leer
- `(invoice_id, position)` eindeutig
- Foreign Key auf `invoices`

### Trigger

`trg_invoice_lines_identity` verhindert, dass eine existierende Positions-ID nachträglich einer anderen Rechnung zugeordnet oder umgeschrieben wird.

## Künftige Milestone-8-Erweiterungen

Die stabilen `invoice_lines.id` sind bereits die Zielidentität für spätere Tabellen wie beispielsweise:

```text
invoice_line_allocations
  invoice_line_id
  project_id / cost_center_id
  amount / percentage
```

und Rechnungen selbst können später über eine typisierte Payment-Allocation mit `bank_transactions` verbunden werden.

Diese Tabellen sind in Milestone 7 absichtlich noch nicht vorhanden.
