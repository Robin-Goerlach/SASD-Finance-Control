# Milestone 8 – SQLite Schema

Milestone 8 ergänzt Migration **7**.

## Neue Tabellen

### `projects`

Stabile Projektstammdaten mit SASD-Nummer `PRJ-xxxxxx`, Name, Beschreibung, optionalem Zeitraum und Aktivstatus.

### `cost_centers`

Kostenstellen mit fachlich stabiler Kennung, Name, Beschreibung und Aktivstatus.

### `invoice_payment_allocations`

Viele-zu-viele-Zuordnung zwischen Rechnungen und Banktransaktionen. Der positive `amount_decimal` beschreibt, welcher Anteil der Banktransaktion die Rechnung begleicht.

Korrekturen erfolgen über `is_voided`, `voided_at_utc`, `void_reason`.

### `contract_payment_matches`

Semantische Relation Vertrag ↔ Banktransaktion ohne eigenen Geldbetrag. Dadurch kann dieselbe Zahlung eine Rechnung begleichen und parallel dem verursachenden Vertrag zugeordnet sein, ohne doppelt verrechnet zu werden.

### `invoice_line_cost_allocations`

Netto-Kostenallokation einer stabilen Rechnungsposition auf optionales Projekt und/oder optionale Kostenstelle.

## Wichtige Indizes

- nur eine aktive Rechnung/Banktransaktion-Paarung,
- nur eine aktive Vertrag/Banktransaktion-Paarung,
- Indizes auf Invoice, Transaction, Contract, Project, CostCenter und InvoiceLine.

## Schutzregeln

- Projekte/Kostenstellen werden deaktiviert statt gelöscht.
- Allokationen/Matches werden storniert statt gelöscht.
- Identitäts- und Betragsfelder einer Allokation sind nach Anlage unveränderlich.
- Rechnungspositionen mit aktiven Abhängigkeiten können nicht geändert/entfernt werden.
- bezahlte Rechnungen können Lieferant/Währung nicht wechseln und nicht direkt storniert werden, solange aktive Zahlungsallokationen existieren.

## Geldwerte

Wie in den bisherigen Finanzmodulen werden Dezimalwerte verlustfrei als invariant formatierte Dezimalstrings gespeichert. Die Geschäftslogik rechnet mit .NET `decimal`.
