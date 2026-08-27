# Milestone 10 – SQLite-Datenmodell für Berichte

## Ergebnis

Milestone 10 führt **keine neue Datenbankmigration** ein.

Aktueller Schema-Stand bleibt:

- Migration 1 – Stammdaten
- Migration 2 – Dokumentenarchiv
- Migration 3 – Banking
- Migration 4 – Zahlungszuordnung
- Migration 5 – Verträge und Abos
- Migration 6 – Eingangsrechnungen
- Migration 7 – Zahlungsabgleich und Kostenallokation
- Migration 8 – Bestellungen

Die Berichte werden aus diesen normalisierten Daten abgeleitet.

## Read-Model-Zuordnungen

### Cashflow

```text
bank_transactions
  booking_date
  amount_decimal
  currency_code
  direction
```

### Lieferantenkosten

```text
bank_transactions
  -> bank_transaction_assignments
  -> suppliers
```

Filter:

- `direction = 'debit'`
- Zeitraum über `booking_date`
- `supplier_id IS NOT NULL`
- `resolution_status <> 'ignored'`

### Kategoriekosten

```text
bank_transactions
  -> bank_transaction_assignments
  -> categories
```

Gleiche Cash-Basis wie Lieferantenkosten.

### Projektkosten

```text
invoices
  -> invoice_lines
  -> invoice_line_cost_allocations
  -> projects
```

Filter:

- Rechnungsdatum im ausgewählten Monat
- Rechnungsstatus `open` oder `disputed`
- Allokation `is_voided = 0`

Betragsbasis: `invoice_line_cost_allocations.net_amount_decimal`.

### Kostenstellenkosten

```text
invoices
  -> invoice_lines
  -> invoice_line_cost_allocations
  -> cost_centers
```

Die Kostenstelle ist eine parallele Dimension zum Projekt.

### Offene Rechnungen zum Stichtag

```text
invoices
  -> invoice_lines
  -> invoice_payment_allocations
  -> bank_transactions
```

- Brutto aus den Positionen
- Zahlungen nur aus aktiven Allokationen
- Bankbuchungsdatum `<= Stichtag`
- Rechnung `open` oder `disputed`

### Ungeklärte Bankbewegungen

```text
bank_transactions
  LEFT JOIN bank_transaction_assignments
```

Ungeklärt:

```text
assignment fehlt
OR resolution_status = 'unresolved'
```

### Fixkosten und Vertragsfristen

```text
contracts
  -> suppliers
```

Fixkosten verwenden `expected_amount_decimal` und `payment_frequency` aktiver bzw. noch laufender gekündigter Verträge.

Fristen verwenden `next_cancellation_deadline`.

## Exakte Dezimalarithmetik

Alle bestehenden Geldspalten sind aus früheren Milestones als Text-Repräsentation eines .NET-`decimal` gespeichert.

Milestone 10 bewahrt dieses Prinzip:

- keine SQL-Aggregation via `REAL`
- kein `double`
- Lesen als `decimal`
- Summierung in .NET
- Währungen separat gruppieren

Dadurch entstehen keine binären Rundungsartefakte durch SQLite-Gleitkommazahlen.

## Warum keine Report-Tabellen?

Berechnete Summen werden in Milestone 10 nicht redundant gespeichert. Ein Report soll den aktuellen Stand der belastbaren Quelldaten wiedergeben.

Persistierte Monats-Snapshots wären erst sinnvoll, wenn fachlich definiert ist:

- wann ein Monat als abgeschlossen gilt,
- wer ihn abschließen darf,
- ob und wie er wieder geöffnet werden kann,
- welche Audit-Historie erforderlich ist,
- wie Nachbuchungen behandelt werden.

Das gehört in einen späteren Audit-/Accounting-Ausbau und wird hier bewusst nicht vorweggenommen.
