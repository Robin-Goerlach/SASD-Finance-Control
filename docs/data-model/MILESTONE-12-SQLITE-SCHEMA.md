# Milestone 12 – SQLite Schema

Migration 9 ergänzt `assets`.

Wesentliche Spalten:
- `id` GUID, Primary Key
- `asset_number` eindeutige `AST-xxxxxx`
- `name`, `status`
- Hersteller/Modell/Seriennummer/Inventarkennzeichen
- Standort/Verantwortlichkeit
- Anschaffungsdatum und Netto-Anschaffungswert
- Garantieende
- optionale FK `source_purchase_order_line_id -> purchase_order_items(id)`
- Notizen sowie Created/Updated UTC

`inventory_tag` ist case-insensitive eindeutig, sofern gesetzt. Physisches Löschen von Assets ist verboten. Herkunft und technische Identität sind unveränderlich.
