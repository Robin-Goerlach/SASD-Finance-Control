# SASD Finance Control – Milestone 13 SQLite Schema

## Schemaänderung

Milestone 13 führt **keine neue Datenbankmigration** ein.

Höchste Schema-Version bleibt:

```text
Migration 9 – Milestone 12 Asset Management
```

## Begründung

Der neue Rechnungspositionsimport ist ein Adapter auf die bereits vorhandenen
fachlichen Objekte:

```text
CSV source row
     |
     v
InvoiceLineImportRow       (nur Vorschau, nicht persistent)
     |
     v
InvoiceLine                (bestehendes Rechnungsmodell)
     |
     v
invoice_lines              (bestehende Tabelle)
```

Die bestätigte Quelldatei nutzt ebenfalls bestehende Strukturen:

```text
CSV file
   |
   v
archived_documents         bestehendes Dokumentenarchiv
   |
   +--> document_links -> Supplier
   |
   +--> document_links -> Invoice
```

Es entstehen bewusst keine Tabellen wie `invoice_import_rows` oder
`invoice_import_staging`. Die Vorschau ist transient. Erst nach ausdrücklicher
Bestätigung werden normale Rechnungspositionen erzeugt.

## Persistenzgarantie Lieferanten

Für die Lieferantenkorrektur ist keine Schemaänderung nötig. `suppliers` bleibt die
maßgebliche Tabelle. Die UI prüft den frisch gespeicherten Datensatz nach dem Write
per ID-Read-back, bevor sie einen eventuell versteckenden Suchfilter zurücksetzt.
